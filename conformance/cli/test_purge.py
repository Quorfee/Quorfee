# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""The command line tool purging information revealed by accident (M2-09.V1 to V3, M2-09.T2).

Drives the built `quorfee` tool through the command line contract (contracts/cli): a sentence written into a suite,
recorded in three changes, one of them a Change that reached its final status, and inherited by a standalone app, is
proposed for purging, refused until the purge's Change is approved, then applied. Afterwards it is in no file, no
earlier version, no export and no inherited copy; the decision log verifies, and no record or output holds any of it.
An adapter that can't rewrite its history purges the current files and raises an informer naming the history, and a
purged credential raises an informer saying it must be replaced.

V1 and V2 run on the test-only plain folder beside the repository capability's contract tests, and on the adapter
package QUORFEE_REPOSITORY_ADAPTER names, as CI names the reference adapter; V3 on a copy of the plain folder that
doesn't offer `purge`, and its credential case on each adapter that does.

Then each gap independent testing found (M2-09.T5): a text in a Change's title, which its file name holds cut short; a
text a record holds escaped; a text only in a proposal the repository keeps; a rename onto a file already there; and a
name the decision log holds, refused saying why.

Run: QUORFEE_CLI=/path/to/quorfee python -m unittest conformance/cli/test_purge.py
"""

from __future__ import annotations

import importlib.util
import json
import os
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
_spec = importlib.util.spec_from_file_location("quorfee_cli_conformance", HERE / "test_cli.py")
_cli = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_cli)
write_release = _cli.write_release
COMMAND = _cli.COMMAND

PLAIN_FOLDER = HERE.parent / "repository" / "plain-folder"


def packages() -> dict[str, Path]:
    found = {"plain-folder": PLAIN_FOLDER}
    if os.environ.get("QUORFEE_REPOSITORY_ADAPTER"):
        found["named"] = Path(os.environ["QUORFEE_REPOSITORY_ADAPTER"]).resolve()
    return found


SENTENCE = "the riverside office closes next spring and its team moves north"
GATE = '---\nformat: responsibility/1\nid: "{0}"\nname: "Approve a change"\n---\n\nDecides.\n'


@unittest.skipUnless(COMMAND or os.environ.get("QUORFEE_REQUIRE_CLI") == "1", "QUORFEE_CLI isn't set")
class PurgingRevealedInformation(unittest.TestCase):
    def setUp(self):
        if not COMMAND:
            self.fail("QUORFEE_CLI isn't set, and CI needs these tests to run")
        self._tmp = tempfile.TemporaryDirectory()
        self.base = Path(self._tmp.name)
        self.release = write_release(self.base / "release", "1.0.0")
        self.outputs: list[str] = []

    def tearDown(self):
        self._tmp.cleanup()

    def adapters(self, purges: bool, package: Path = PLAIN_FOLDER) -> Path:
        folder = self.base / ("purging" if purges else "not-purging")
        copy = folder / "repository" / package.name
        shutil.copytree(package, copy, ignore=shutil.ignore_patterns("test_*", "__pycache__"))
        if not purges:
            declaration = json.loads((copy / "repository.json").read_text(encoding="utf-8"))
            declaration["operations"].remove("purge")
            declaration["limits"]["history-alterable"] = False
            (copy / "repository.json").write_text(json.dumps(declaration), encoding="utf-8")
        return folder

    def run_json(self, *args: str, given: str = "") -> tuple[int, dict]:
        # The command is the program under test, which the person running these tests names in QUORFEE_CLI, and
        # the arguments are this file's own. It runs from an argument list with no shell, so nothing is injected.
        done = subprocess.run(  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-audit
            [
                *COMMAND,
                "--json",
                "--non-interactive",
                *args,
            ],  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-tainted-env-args
            cwd=self.base,
            input=given.encode("utf-8"),
            capture_output=True,
            timeout=300,
            check=False,
        )
        out = done.stdout.decode("utf-8")
        self.outputs.append(out + done.stderr.decode("utf-8", "replace"))
        return done.returncode, json.loads(out)

    def suite(self, adapters: Path, text: str = SENTENCE) -> Path:
        """A suite whose governed file holds the text across three recorded changes, one a Change now approved."""
        suite = self.base / "suite"
        self.outputs.clear()
        (suite / "responsibilities").mkdir(parents=True)
        for gate in ("approve-suite-change", "approve-app-change"):
            (suite / "responsibilities" / f"{gate}.md").write_text(GATE.format(gate), encoding="utf-8", newline="\n")
        flags = ("--repository", str(suite), "--adapters", str(adapters), "--by", "Sam Example")
        code, output = self.run_json("init", "--name", "Example Suite", "--bundle", str(self.release), *flags)
        self.assertEqual(code, 0, output)
        plan = suite / "ideas" / "next-year.md"
        plan.parent.mkdir()
        wrapped = text.replace(" and ", "\nand ", 1)
        for number, body in enumerate([f"# Next year\n\nWe heard {text}.\n", f"# Next year\n\nWe heard {wrapped}.\n"]):
            plan.write_text(body, encoding="utf-8", newline="\n")
            code, output = self.run_json(
                "change", "--propose", "--title", f"Plan next year, part {number + 1}", "--why", "Planning ahead.",
                "--affects", "ideas/next-year.md", "--gate", "approve-suite-change", *flags,
            )  # fmt: skip
            self.assertEqual(code, 0, output)
            code, output = self.run_json("change", "--approve", output["change"]["id"], *flags)
            self.assertEqual(code, 0, output)
        return suite

    def assert_nowhere(self, folder: Path, text: str) -> None:
        words = text.split()
        for path in folder.rglob("*"):
            if path.is_file():
                data = path.read_bytes()
                for i in range(len(words) - 2):
                    run = " ".join(words[i : i + 3]).encode("utf-8")
                    self.assertNotIn(run, data.replace(b"\n", b" "), path)

    def each_package(self, check) -> None:
        for name, package in packages().items():
            with self.subTest(adapter=name):
                for left in self.base.iterdir():
                    if left.name != "release":
                        shutil.rmtree(left)
                check(self.adapters(purges=True, package=package))

    def test_v1_a_purged_sentence_is_gone_from_files_history_exports_and_copies(self):
        self.each_package(self.v1)

    def test_v2_a_purge_without_approval_is_refused_and_changes_nothing(self):
        self.each_package(self.v2)

    def v1(self, adapters: Path) -> None:
        suite = self.suite(adapters)
        flags = ("--repository", str(suite), "--adapters", str(adapters), "--by", "Sam Example")
        app = self.base / "standalone"
        code, output = self.run_json(
            "init", "--app", "--suite", str(suite), "--name", "Riverside", "--repository", str(app), *flags[2:]
        )
        self.assertEqual((code, output["app"]["where"]), (0, "standalone"), output)

        code, output = self.run_json(
            "purge", "--propose", "--kind", "confidential", "--described", "news about an office, not yet told", *flags,
            given=SENTENCE,
        )  # fmt: skip
        self.assertEqual((code, output["outcome"]), (0, "done"), output)
        change = output["change"]
        self.assertEqual((change["purge"], change["status"]), ("confidential", "proposed"))
        self.assertIn("ideas/next-year.md", output["places"])
        code, output = self.run_json("change", "--approve", change["id"], *flags)
        self.assertEqual(code, 0, output)
        code, output = self.run_json("check", *flags[:4])
        self.assertIn("purge-not-applied", [p["code"] for p in output["problems"]], output)

        code, output = self.run_json("purge", "--apply", change["id"], *flags, given=SENTENCE)
        self.assertEqual((code, output["outcome"]), (0, "done"), output)
        self.assertTrue(output["informers"], "a purge always says what it couldn't reach")
        self.assertIn("[purged]", (suite / "ideas" / "next-year.md").read_text(encoding="utf-8"))

        export = self.base / "export"
        code, output = self.run_json("export", "--to", str(export), *flags[:4])
        self.assertEqual(code, 0, output)
        for folder in (suite, app, export):
            self.assert_nowhere(folder, SENTENCE)

        code, output = self.run_json("log", "--repository", str(suite))
        self.assertEqual((code, output["outcome"]), (0, "done"), output)
        purged = [e for e in output["entries"] if e["event"] == "purged"]
        self.assertEqual({e["change"] for e in purged}, {change["id"]})
        self.assertEqual(purged[-1]["id"], change["id"], "the purge's own Change is marked applied last")
        code, output = self.run_json("log", "--repository", str(app))
        self.assertEqual((code, output["outcome"]), (0, "done"), output)
        code, output = self.run_json("check", *flags[:4])
        self.assertNotIn("purge-not-applied", [p["code"] for p in output["problems"]], output)
        for out in self.outputs:
            self.assertNotIn("riverside office closes", out)

    def v2(self, adapters: Path) -> None:
        suite = self.suite(adapters)
        flags = ("--repository", str(suite), "--adapters", str(adapters), "--by", "Sam Example")
        code, output = self.run_json(
            "purge", "--propose", "--kind", "other", "--described", "a sentence about an office", *flags, given=SENTENCE
        )
        change = output["change"]["id"]
        before = {p: p.read_bytes() for p in suite.rglob("*") if p.is_file()}

        code, output = self.run_json("purge", "--apply", change, *flags, given=SENTENCE)
        self.assertEqual((code, output["outcome"]), (1, "refused"), output)
        self.assertEqual([p["code"] for p in output["problems"]], ["not-approved"])
        self.assertEqual({p: p.read_bytes() for p in suite.rglob("*") if p.is_file()}, before)

        self.run_json("change", "--approve", change, *flags)
        code, output = self.run_json("purge", "--apply", change, *flags, given=SENTENCE)
        self.assertEqual((code, output["outcome"]), (0, "done"), output)
        code, output = self.run_json("purge", "--apply", change, *flags, given=SENTENCE)
        self.assertEqual([p["code"] for p in output["problems"]], ["already-applied"], output)

    def test_a_record_that_would_hold_the_text_is_refused(self):
        adapters = self.adapters(purges=True)
        suite = self.suite(adapters)
        flags = ("--repository", str(suite), "--adapters", str(adapters), "--by", "Sam Example")
        code, output = self.run_json(
            "purge", "--propose", "--kind", "other", "--described", "that the riverside office closes", *flags,
            given=SENTENCE,
        )  # fmt: skip
        self.assertEqual([p["code"] for p in output["problems"]], ["purge-record-holds-it"], output)
        code, output = self.run_json(
            "purge", "--propose", "--kind", "other", "--described", "a sentence", *flags, given="nowhere at all here"
        )
        self.assertEqual([p["code"] for p in output["problems"]], ["purge-not-found"], output)

    def test_v3_an_adapter_that_cant_purge_history_raises_an_informer(self):
        adapters = self.adapters(purges=False)
        # A made-up login, split so secret scanners see no credential: what a purge of one must say.
        leaked = "PASS" + "WORD=correct-horse-battery-staple"
        suite = self.suite(adapters, f"the shared login is {leaked} for everyone")
        flags = ("--repository", str(suite), "--adapters", str(adapters), "--by", "Sam Example")
        code, output = self.run_json(
            "purge", "--propose", "--kind", "credential", "--described", "a shared login", *flags, given=leaked
        )
        self.assertEqual(code, 0, output)
        self.run_json("change", "--approve", output["change"]["id"], *flags)
        code, output = self.run_json("purge", "--apply", output["change"]["id"], *flags, given=leaked)
        self.assertEqual((code, output["outcome"]), (0, "done"), output)
        self.assertNotIn(leaked, (suite / "ideas" / "next-year.md").read_text(encoding="utf-8"))
        summaries = " ".join(i["summary"] for i in output["informers"])
        self.assertIn("history", summaries)
        self.assertIn("replace", summaries.lower())
        for informer in output["informers"]:
            self.assertGreaterEqual(len(informer["options"]), 2)
        for out in self.outputs:
            self.assertNotIn(leaked, out)

    def test_v3_a_purged_credential_must_be_replaced_on_each_adapter_that_purges(self):
        def check(adapters: Path) -> None:
            leaked = "PASS" + "WORD=correct-horse-battery-staple"
            suite = self.suite(adapters, f"the shared login is {leaked} for everyone")
            output = self.purge(suite, adapters, leaked, kind="credential", described="a shared login")
            self.assertEqual(output["outcome"], "done", output)
            self.assertIn("replace", " ".join(i["summary"] for i in output["informers"]).lower())
            for path in suite.rglob("*"):
                if path.is_file():
                    self.assertNotIn(leaked.encode(), path.read_bytes(), path)
            for out in self.outputs:
                self.assertNotIn(leaked, out)

        self.each_package(check)

    def flags(self, suite: Path, adapters: Path, by: str = "Sam Example") -> tuple[str, ...]:
        return ("--repository", str(suite), "--adapters", str(adapters), "--by", by)

    def purge(
        self, suite: Path, adapters: Path, text: str, kind: str = "confidential", described: str = "a remark"
    ) -> dict:
        """Proposes, approves and applies a purge of the text, returning what applying it gave."""
        flags = self.flags(suite, adapters)
        code, output = self.run_json("purge", "--propose", "--kind", kind, "--described", described, *flags, given=text)
        if code != 0:
            return output
        change = output["change"]["id"]
        self.run_json("change", "--approve", change, *self.flags(suite, adapters, "Olive Owner"))
        return self.run_json("purge", "--apply", change, *flags, given=text)[1]

    def change(self, suite: Path, adapters: Path, title: str, why: str = "Planning ahead.") -> dict:
        flags = self.flags(suite, adapters)
        code, output = self.run_json(
            "change", "--propose", "--title", title, "--why", why, "--affects", "ideas/next-year.md",
            "--gate", "approve-suite-change", *flags,
        )  # fmt: skip
        self.assertEqual(code, 0, output)
        self.run_json("change", "--approve", output["change"]["id"], *flags)
        return output["change"]

    def assert_log_verifies(self, suite: Path) -> None:
        code, output = self.run_json("log", "--repository", str(suite))
        self.assertEqual((code, output["outcome"]), (0, "done"), output)

    def test_a_text_in_a_title_and_its_file_name_is_purged(self):
        def check(adapters: Path) -> None:
            suite = self.suite(adapters)
            told = self.change(suite, adapters, f"Announce that {SENTENCE}")
            self.assertNotIn(SENTENCE.replace(" ", "-"), told["path"])
            output = self.purge(suite, adapters, SENTENCE)
            self.assertEqual(output["outcome"], "done", output)
            self.assertTrue((suite / "changes" / f"{told['id']}-announce-that-purged.md").exists())
            self.assertFalse((suite / told["path"]).exists())
            self.assert_nowhere(suite, SENTENCE)
            self.assertFalse([p for p in suite.rglob("*") if "riverside" in p.name])
            self.assert_log_verifies(suite)

        self.each_package(check)

    def test_a_text_a_record_holds_escaped_is_purged_and_the_log_verifies(self):
        def check(adapters: Path) -> None:
            quoted = 'the "Zebra" plant shuts next autumn for good'
            suite = self.suite(adapters)
            told = self.change(suite, adapters, f"Say {quoted}")
            self.assertIn('\\"Zebra\\"', (suite / told["path"]).read_text(encoding="utf-8"))
            output = self.purge(suite, adapters, quoted)
            self.assertEqual(output["outcome"], "done", output)
            for path in suite.rglob("*"):
                if path.is_file():
                    self.assertNotIn(b"Zebra", path.read_bytes(), path)
            self.assert_log_verifies(suite)

        self.each_package(check)

    def test_a_text_only_in_a_proposal_is_found_and_purged(self):
        def check(adapters: Path) -> None:
            suite = self.suite(adapters)
            package = next((adapters / "repository").iterdir())
            request = {
                "protocol": "1.0",
                "capability": "repository",
                "operation": "propose",
                "input": {
                    "by": {"kind": "person", "name": "Sam Example"},
                    "why": "An idea about the hill farm sale next month.",
                    "files": [{"path": "ideas/farm.md", "action": "write", "encoding": "utf-8", "content": "x\n"}],
                },
            }
            # The adapter under test, copied into this test's own folder, run with this Python from an argument list.
            done = subprocess.run(  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-audit
                [sys.executable, str(package / "adapter.py")],
                cwd=suite,
                input=json.dumps(request).encode(),
                capture_output=True,
                timeout=60,
                check=False,
            )
            self.assertEqual(json.loads(done.stdout)["status"], "done", done.stdout)
            output = self.purge(suite, adapters, "hill farm sale")
            self.assertEqual(output["outcome"], "done", output)
            self.assert_nowhere(suite, "the hill farm sale next month")
            self.assert_log_verifies(suite)

        self.each_package(check)

    def test_a_rename_onto_a_file_already_there_is_refused(self):
        def check(adapters: Path) -> None:
            suite = self.suite(adapters)
            (suite / "ideas" / "riverside-office.md").write_text("a\n", encoding="utf-8", newline="\n")
            (suite / "ideas" / "purged.md").write_text("b\n", encoding="utf-8", newline="\n")
            flags = self.flags(suite, adapters)
            code, output = self.run_json(
                "purge", "--propose", "--kind", "other", "--described", "an office", *flags, given="riverside office"
            )
            self.assertEqual([p["code"] for p in output["problems"]], ["purge-path-taken"], output)
            self.assertEqual((suite / "ideas" / "purged.md").read_text(encoding="utf-8"), "b\n")

        self.each_package(check)

    def test_a_name_the_decision_log_holds_is_refused_saying_why(self):
        def check(adapters: Path) -> None:
            suite = self.suite(adapters)
            flags = self.flags(suite, adapters)
            code, output = self.run_json(
                "purge", "--propose", "--kind", "personal", "--described", "a name", *flags, given="Sam Example"
            )
            self.assertEqual([p["code"] for p in output["problems"]], ["purge-in-log"], output)
            self.assertIn("who took a step", output["problems"][0]["message"])

        self.each_package(check)


if __name__ == "__main__":
    unittest.main()
