# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""The command line tool changing a suite's profile through a Change (M2-02.R2, M2-02.T2).

Drives the built `quorfee` tool through the command line contract (contracts/cli): in a suite with a set-up profile and
two apps inside it, each with a requirements file, `profile --propose --file` proposes changing an adapter as a Change
through the gate the profile names, refused at `--apply` until it is approved. Once approved and applied, the profile
binds the new adapter, both apps' `app.md` carry `regenerate`, the requirements files are byte for byte as they were,
and the change is recorded through the repository adapter as one change of the profile and the two `app.md` files.

This is the builder's own run of M2-02.V2's steps. A separate Tester's run is what verifies M2-02.V2.

The adapters are the test-only plain folder beside the repository capability's contract tests, always, and the
adapter package QUORFEE_REPOSITORY_ADAPTER names, as CI names the reference adapter.

Run: QUORFEE_CLI=/path/to/quorfee python -m unittest conformance/cli/test_profile.py
"""

from __future__ import annotations

import importlib.util
import json
import os
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
CONTRACTS = HERE.parents[1] / "contracts"
_spec = importlib.util.spec_from_file_location("quorfee_cli_conformance", HERE / "test_cli.py")
_cli = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_cli)
write_release = _cli.write_release
COMMAND = _cli.COMMAND

GATE = '---\nformat: responsibility/1\nid: "{0}"\nname: "Approve a change"\n---\n\nDecides.\n'
REQUIREMENTS = "# Requirements\n\nMembers book a court a week ahead.\n"


def packages() -> dict[str, Path]:
    found = {"plain-folder": HERE.parent / "repository" / "plain-folder"}
    if os.environ.get("QUORFEE_REPOSITORY_ADAPTER"):
        found["named"] = Path(os.environ["QUORFEE_REPOSITORY_ADAPTER"]).resolve()
    return found


def profile(adapter: str, storage: str) -> str:
    return (
        '---\nformat: profile/2\ninterview: "setup"\nowner-type: "individual"\nowner: "Sam Example"\n'
        f'adapters:\n  repository: "{adapter}"\n  storage: "{storage}"\n---\n# Profile\n\nSam\'s own notes.\n'
    )


@unittest.skipUnless(COMMAND or os.environ.get("QUORFEE_REQUIRE_CLI") == "1", "QUORFEE_CLI isn't set")
class ChangingTheProfile(unittest.TestCase):
    def setUp(self):
        if not COMMAND:
            self.fail("QUORFEE_CLI isn't set, and CI needs these tests to run")
        self._tmp = tempfile.TemporaryDirectory()
        self.base = Path(self._tmp.name)
        self.release = write_release(self.base / "release", "1.0.0")
        self.cli_schema = json.loads((CONTRACTS / "cli" / "cli.schema.json").read_text(encoding="utf-8"))

    def tearDown(self):
        self._tmp.cleanup()

    def run_json(self, *args: str) -> tuple[int, dict]:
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
            capture_output=True,
            timeout=300,
            check=False,
        )
        output = json.loads(done.stdout.decode("utf-8"))
        try:
            import jsonschema
        except ImportError:
            if os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1":
                raise
        else:
            jsonschema.validate(output, self.cli_schema)
        return done.returncode, output

    def adapters(self, label: str, package: Path) -> Path:
        folder = self.base / f"adapters-{label}"
        shutil.copytree(package, folder / "repository" / label, ignore=shutil.ignore_patterns("test_*", "__pycache__"))
        return folder

    def test_an_adapter_change_marks_both_apps_and_edits_no_requirements(self):
        for label, package in packages().items():
            with self.subTest(adapter=label):
                adapter_id = json.loads((package / "repository.json").read_text(encoding="utf-8"))["package"]["id"]
                adapters = self.adapters(label, package)
                suite = self.base / f"suite-{label}"
                (suite / "responsibilities").mkdir(parents=True)
                (suite / "responsibilities" / "approve-suite-change.md").write_text(
                    GATE.format("approve-suite-change"), encoding="utf-8", newline="\n"
                )
                flags = ("--repository", str(suite), "--adapters", str(adapters), "--by", "Sam Example")
                code, output = self.run_json("init", "--name", "Example Suite", "--bundle", str(self.release), *flags)
                self.assertEqual(code, 0, output)
                for name in ("Tennis Club", "Golf Club"):
                    code, output = self.run_json("init", "--app", "--name", name, *flags)
                    self.assertEqual(code, 0, output)

                # The profile set up, and each app's requirements written, through a Change the owner approves.
                (suite / "profile.md").write_text(profile(adapter_id, "example/plain-files"), encoding="utf-8")
                apps = ("tennis-club", "golf-club")
                for app in apps:
                    written = suite / "apps" / app / "requirements" / "requirements.md"
                    written.parent.mkdir(parents=True, exist_ok=True)
                    written.write_text(REQUIREMENTS, encoding="utf-8", newline="\n")
                code, output = self.run_json(
                    "change", "--propose", "--title", "Set up the profile and requirements", "--why", "Starting out.",
                    "--affects", "profile.md", "--affects", "apps/tennis-club/requirements/requirements.md",
                    "--affects", "apps/golf-club/requirements/requirements.md", "--gate", "approve-suite-change", *flags,
                )  # fmt: skip
                self.assertEqual(code, 0, output)
                code, output = self.run_json("change", "--approve", output["change"]["id"], *flags)
                self.assertEqual(code, 0, output)
                before = {app: (suite / "apps" / app / "requirements" / "requirements.md").read_bytes() for app in apps}

                # The adapter change, proposed as a Change through the gate the profile names.
                proposed = self.base / f"proposed-{label}.md"
                proposed.write_text(profile(adapter_id, "example/cloud-files"), encoding="utf-8")
                code, output = self.run_json(
                    "profile", "--propose", "--file", str(proposed), "--why", "Keep files in the cloud.", *flags
                )
                self.assertEqual((code, output["outcome"], output["applied"]), (0, "done", False), output)
                change = output["change"]
                self.assertEqual((change["title"], change["status"]), ("Change the suite's profile", "proposed"))
                self.assertEqual(change["gate"], "approve-suite-change")
                self.assertEqual(sorted(output["marked"]), sorted(apps))
                self.assertEqual(
                    output["profileChanges"],
                    ["The storage adapter changes from example/plain-files to example/cloud-files."],
                )
                self.assertIn("example/plain-files", (suite / "profile.md").read_text(encoding="utf-8"))

                code, output = self.run_json("profile", "--apply", change["id"], *flags)
                self.assertEqual((code, output["outcome"]), (1, "refused"), output)
                self.assertEqual([p["code"] for p in output["problems"]], ["not-approved"])

                code, output = self.run_json("change", "--approve", change["id"], *flags)
                self.assertEqual(code, 0, output)
                code, output = self.run_json("profile", "--apply", change["id"], *flags)
                self.assertEqual((code, output["outcome"], output["applied"]), (0, "done", True), output)

                text = (suite / "profile.md").read_text(encoding="utf-8")
                self.assertIn('  storage: "example/cloud-files"\n', text)
                self.assertTrue(text.endswith("Sam's own notes.\n"), text)
                for app in apps:
                    self.assertIn(
                        f'regenerate: "{change["id"]}"\n', (suite / "apps" / app / "app.md").read_text(encoding="utf-8")
                    )
                    self.assertEqual(
                        (suite / "apps" / app / "requirements" / "requirements.md").read_bytes(), before[app]
                    )

                code, output = self.run_json("check", *flags[:4])
                self.assertEqual((code, output["outcome"]), (0, "done"), output)
                code, output = self.run_json("export", "--to", str(self.base / f"export-{label}"), *flags[:4])
                self.assertEqual(code, 0, output)
                history = json.loads((self.base / f"export-{label}" / "history.json").read_text(encoding="utf-8"))
                last = history["changes"][-1]
                self.assertEqual(
                    sorted(f["path"] for f in last["files"]),
                    ["apps/golf-club/app.md", "apps/tennis-club/app.md", "profile.md"],
                )
                self.assertEqual(last["by"], {"kind": "person", "name": "Sam Example"})


if __name__ == "__main__":
    unittest.main()
