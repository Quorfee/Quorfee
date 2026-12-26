# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""The reference repository adapter's own tests: what only git shows (M2-07.T3).

The capability's contract tests (M2-07.V1) drive this adapter through the contract alone.
These check the mapping onto git that the contract can't see: the owner's checked-out files follow the accepted
state, an edit the owner hasn't recorded is never overwritten, a commit made with git directly reads as a person's
change, proposals stay off the accepted branch, the owner's git settings aren't used, a path into .git is
refused, and a purge leaves no object, reflog or remote-tracking ref in .git that holds what it purged (M2-09.T3).

Needs git on the PATH. Run: python -m unittest adapters/repository/git/test_adapter.py
"""

from __future__ import annotations

import json
import os
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

ADAPTER = Path(__file__).resolve().parent / "adapter.py"
SAM = {"kind": "person", "name": "Sam Example"}
ARCHITECT = {"kind": "ai-role", "role": "architect", "provider": "example-provider", "model": "example-model-1"}
CLEAN_GIT = {**os.environ, "GIT_CONFIG_NOSYSTEM": "1", "GIT_CONFIG_GLOBAL": os.devnull}


def write(path: str, content: str) -> dict:
    return {"path": path, "action": "write", "encoding": "utf-8", "content": content}


@unittest.skipUnless(shutil.which("git"), "git isn't installed")
class GitAdapterTests(unittest.TestCase):
    def setUp(self):
        self.folder = Path(tempfile.mkdtemp(prefix="quorfee-git-"))
        self.addCleanup(shutil.rmtree, self.folder, ignore_errors=True)

    def call(self, operation: str, data: dict, expect: str = "done", env: dict | None = None) -> dict:
        request = {"protocol": "1.0", "capability": "repository", "operation": operation, "input": data}
        # The program is this adapter, run with this Python from an argument list with no shell, so nothing is injected.
        done = subprocess.run(  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-audit
            [sys.executable, str(ADAPTER)],
            cwd=self.folder,
            input=json.dumps(request).encode(),
            capture_output=True,
            env=env,
            timeout=60,
            check=False,
        )
        self.assertEqual(done.returncode, 0, done.stderr.decode())
        response = json.loads(done.stdout)
        self.assertEqual(response["status"], expect, response)
        return response["result"]

    def git(self, *args: str, env: dict | None = None) -> str:
        done = subprocess.run(["git", *args], cwd=self.folder, capture_output=True, env=env or CLEAN_GIT, check=True)
        return done.stdout.decode().strip()

    def test_checked_out_files_follow_the_accepted_state(self):
        self.call(
            "record", {"by": SAM, "why": "Start.", "files": [write("suite.md", "one\n"), write("rules/a.md", "a\n")]}
        )
        self.assertEqual((self.folder / "suite.md").read_text(), "one\n")
        self.assertEqual(self.git("symbolic-ref", "HEAD"), "refs/heads/main")
        self.assertEqual(self.git("status", "--porcelain"), "")
        p1 = self.call("propose", {"by": ARCHITECT, "why": "More.", "files": [write("rules/b.md", "b\n")]})["proposal"]
        self.assertFalse((self.folder / "rules" / "b.md").exists(), "a proposal is held apart")
        self.call("accept", {"proposal": p1, "by": SAM, "gate": "approve-suite-change"})
        self.assertEqual((self.folder / "rules" / "b.md").read_text(), "b\n")
        self.call("record", {"by": SAM, "why": "Less.", "files": [{"path": "rules/a.md", "action": "remove"}]})
        self.assertFalse((self.folder / "rules" / "a.md").exists())
        self.assertEqual(self.git("status", "--porcelain"), "")

    def test_an_unrecorded_edit_is_never_overwritten(self):
        self.call(
            "record", {"by": SAM, "why": "Start.", "files": [write("suite.md", "one\n"), write("notes.md", "n\n")]}
        )
        (self.folder / "notes.md").write_text("the owner's own edit\n")
        self.call("record", {"by": SAM, "why": "Change the suite.", "files": [write("suite.md", "two\n")]})
        self.assertEqual((self.folder / "suite.md").read_text(), "two\n")
        self.assertEqual((self.folder / "notes.md").read_text(), "the owner's own edit\n")
        # The same file changed by both: the recorded change is kept, and the owner's edit is still in the folder.
        (self.folder / "suite.md").write_text("the owner's other edit\n")
        self.call("record", {"by": SAM, "why": "Change it again.", "files": [write("suite.md", "three\n")]})
        self.assertEqual((self.folder / "suite.md").read_text(), "the owner's other edit\n")
        self.assertEqual(self.call("read", {"paths": ["suite.md"]})["files"][0]["content"], "three\n")

    def test_files_already_written_as_recorded_leave_nothing_to_show(self):
        self.call("record", {"by": SAM, "why": "Start.", "files": [write("suite.md", "one\n"), write("old.md", "o\n")]})
        (self.folder / "suite.md").write_text("two\n")
        (self.folder / "new.md").write_text("n\n")
        (self.folder / "old.md").unlink()
        files = [write("suite.md", "two\n"), write("new.md", "n\n"), {"path": "old.md", "action": "remove"}]
        self.call("record", {"by": SAM, "why": "Written first.", "files": files})
        self.assertEqual(self.git("status", "--porcelain"), "")

    def test_a_commit_made_with_git_reads_as_a_persons_change(self):
        self.call("record", {"by": SAM, "why": "Start.", "files": [write("suite.md", "one\n")]})
        (self.folder / "extra.md").write_text("by hand\n")
        self.git("add", "extra.md")
        hand = {**CLEAN_GIT, "GIT_AUTHOR_NAME": "Alex Example", "GIT_AUTHOR_EMAIL": "alex@example.invalid"}
        hand |= {"GIT_COMMITTER_NAME": "Alex Example", "GIT_COMMITTER_EMAIL": "alex@example.invalid"}
        self.git("commit", "-q", "-m", "Add a file by hand.", env=hand)
        latest = self.call("history", {"limit": 1})["changes"][0]
        self.assertEqual(latest["by"], {"kind": "person", "name": "Alex Example"})
        self.assertEqual(latest["why"], "Add a file by hand.")
        self.assertEqual(latest["files"], [{"path": "extra.md", "action": "write"}])

    def test_actors_and_acceptance_are_kept_in_the_commit(self):
        self.call("record", {"by": SAM, "why": "Start.", "files": [write("suite.md", "one\n")]})
        p1 = self.call("propose", {"by": ARCHITECT, "why": "Add a rule.", "files": [write("rules/r.md", "r\n")]})[
            "proposal"
        ]
        point = self.call("accept", {"proposal": p1, "by": SAM, "gate": "approve-suite-change", "change": "0001"})[
            "point"
        ]
        body = self.git("show", "-s", "--format=%B", point)
        self.assertIn("Quorfee-By: " + json.dumps(ARCHITECT, separators=(",", ":")), body)
        self.assertIn('"gate":"approve-suite-change"', body)
        self.assertEqual(self.git("show", "-s", "--format=%an", point), "architect (example-provider, example-model-1)")
        self.assertEqual(
            self.git("for-each-ref", "--format=%(refname)", "refs/quorfee/"), f"refs/quorfee/accepted/{p1}"
        )
        # The proposal's own commit isn't listed as a recorded change; the acceptance is.
        listed = self.call("history", {})["changes"]
        self.assertEqual([c["why"] for c in listed], ["Add a rule.", "Start."])
        self.assertEqual(len(listed[0]["parents"]), 1)

    def test_the_owners_git_settings_are_not_used(self):
        home = self.folder / ".." / f"{self.folder.name}-home"
        home.mkdir()
        self.addCleanup(shutil.rmtree, home, ignore_errors=True)
        (home / ".gitconfig").write_text("[commit]\n\tgpgsign = true\n[user]\n\tname = Someone Else\n")
        env = {**os.environ, "HOME": str(home), "XDG_CONFIG_HOME": str(home)}
        env.pop("GIT_CONFIG_GLOBAL", None)
        point = self.call("record", {"by": SAM, "why": "Start.", "files": [write("suite.md", "one\n")]}, env=env)[
            "point"
        ]
        self.assertEqual(self.git("show", "-s", "--format=%an", point), "Sam Example")

    def test_a_path_into_git_is_refused(self):
        self.call("record", {"by": SAM, "why": "Start.", "files": [write("suite.md", "one\n")]})
        self.call("record", {"by": SAM, "why": "Sneak.", "files": [write(".git/config", "x\n")]}, expect="refused")
        # Built from parts: a path the adapter must refuse, not one these tests read.
        self.call("read", {"paths": ["rules/" + ".." + "/suite.md"]}, expect="refused")

    def test_export_refuses_a_folder_that_is_not_empty(self):
        self.call("record", {"by": SAM, "why": "Start.", "files": [write("suite.md", "one\n")]})
        out = self.folder.parent / f"{self.folder.name}-export"
        self.addCleanup(shutil.rmtree, out, ignore_errors=True)
        out.mkdir()
        (out / "something").write_text("x")
        self.call("export", {"to": str(out)}, expect="refused")

    def purge_story(self, sentence: str) -> dict:
        self.call("record", {"by": SAM, "why": "Start.", "files": [write("suite.md", "one\n")]})
        self.call("record", {"by": SAM, "why": f"Note {sentence}.", "files": [write("notes.md", f"{sentence}\n")]})
        self.call("record", {"by": SAM, "why": "Tidy.", "files": [write("notes.md", "nothing\n")]})
        self.call("propose", {"by": SAM, "why": "Again.", "files": [write("again.md", f"said {sentence}\n")]})
        tip = self.git("rev-parse", "HEAD")
        return {"texts": [sentence], "by": SAM, "gate": "approve-suite-change", "change": "0001", "base": tip}

    def test_a_purge_leaves_nothing_in_git_that_holds_the_text(self):
        sentence = "the riverside office closes next spring"
        request = self.purge_story(sentence)
        # A remote's copy, as a clone or a push would leave it, and the reflogs git keeps of every move.
        self.git("update-ref", "refs/remotes/origin/main", "HEAD")
        self.git("config", "remote.origin.url", str(self.folder.parent / "elsewhere.git"))
        # Two stash entries, the older one holding the text: both are kept, rewritten.
        for i, body in enumerate([f"{sentence}\n", "plain\n"]):
            (self.folder / "notes.md").write_text(body)
            self.git(
                "-c", "user.name=Sam", "-c", "user.email=sam@example.invalid", "stash", "push", "-q", "-m", f"wip {i}"
            )
        result = self.call("purge", request)
        self.assertEqual(result["found"]["changes"], 1)
        self.assertEqual(result["found"]["proposals"], 1)
        self.assertIn("origin", result["unreached"][0]["place"])
        self.assertEqual(self.git("for-each-ref", "refs/remotes/"), "")
        self.assertEqual(result["point"], self.git("rev-parse", "HEAD"))
        self.assertEqual((self.folder / "notes.md").read_text(), "nothing\n")
        self.assertEqual(self.git("status", "--porcelain"), "")
        self.assertEqual(len(self.git("stash", "list").splitlines()), 2)
        self.assertIn("[purged]", self.git("stash", "show", "-p", "stash@{1}"))
        everything = subprocess.run(
            ["git", "cat-file", "--batch-all-objects", "--batch"], cwd=self.folder, capture_output=True, check=True
        ).stdout
        self.assertNotIn(sentence.encode(), everything)
        self.assertIn(b"Note [purged].", everything)
        for log in (self.folder / ".git").rglob("*"):
            if log.is_file() and not log.name.endswith((".pack", ".idx")):
                self.assertNotIn(sentence.encode(), log.read_bytes(), log)

    def test_a_purge_from_an_old_reading_or_that_would_join_two_paths_changes_nothing(self):
        request = self.purge_story("old site")
        before = self.git("rev-parse", "HEAD")
        self.call("purge", {**request, "base": self.git("rev-parse", "HEAD~1")}, expect="refused")
        self.call(
            "record", {"by": SAM, "why": "Two.", "files": [write("old site.md", "a\n"), write("purged.md", "b\n")]}
        )
        self.call("purge", {**request, "base": self.git("rev-parse", "HEAD")}, expect="needs-choice")
        self.assertEqual(self.git("rev-parse", "HEAD~1"), before)

    def test_a_purge_works_in_a_repository_with_sha_256_ids(self):
        env = {**CLEAN_GIT, "GIT_DEFAULT_HASH": "sha256"}
        self.call("record", {"by": SAM, "why": "Start.", "files": [write("notes.md", "the hill farm sale\n")]}, env=env)
        self.assertEqual(self.git("rev-parse", "--show-object-format"), "sha256")
        tip = self.git("rev-parse", "HEAD")
        request = {
            "texts": ["hill farm sale"],
            "by": SAM,
            "gate": "approve-suite-change",
            "change": "0001",
            "base": tip,
        }
        result = self.call("purge", request, env=env)
        self.assertEqual(result["found"]["changes"], 1)
        self.assertEqual(len(result["point"]), 64)
        self.assertEqual((self.folder / "notes.md").read_text(), "the [purged]\n")

    def test_a_purge_renames_branches_and_tags_that_hold_the_text_and_tells_what_it_left(self):
        request = self.purge_story("old site")
        self.git("branch", "old-site-move", "HEAD~1")
        self.git(
            "-c",
            "user.name=Sam",
            "-c",
            "user.email=sam@example.invalid",
            "tag",
            "-a",
            "-m",
            "Before the old site went.",
            "v1",
            "HEAD~1",
        )
        # A copy on another branch, wrapped onto two lines: not what the core asked for, so it is told, not purged.
        self.git("checkout", "-q", "-b", "draft", "HEAD~2")
        (self.folder / "draft.md").write_text("the old\nsite\n")
        self.git("add", "draft.md")
        self.git("-c", "user.name=Sam", "-c", "user.email=sam@example.invalid", "commit", "-q", "-m", "Draft.")
        self.git("checkout", "-q", "main")
        result = self.call("purge", {**request, "texts": ["old site", "old-site"]})
        names = self.git("for-each-ref", "--format=%(refname)")
        self.assertNotIn("old-site", names)
        self.assertIn("refs/heads/purged-move", names)
        self.assertNotIn("old site", self.git("cat-file", "-p", "v1"))
        self.assertTrue(any("written another way" in u["place"] for u in result["unreached"]), result["unreached"])


if __name__ == "__main__":
    unittest.main()
