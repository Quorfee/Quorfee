# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""The command line tool provisioning a suite repository through a repository adapter (M2-07.R2, M2-07.T4).

Drives the built `quorfee` tool through the command line contract (contracts/cli): `init` with a folder of installed
adapters makes the suite repository through the free one on the owner's own machine, records its binding in the
profile and every file as the first change; `status` names the adapter; `export` writes the whole history in the
neutral format (repository-history/1), which is checked against its schema. With a preference that isn't installed,
or two free local adapters and no preference, `init` refuses and writes nothing. `interview`, run later in a terminal,
records the profile it writes through the same adapter (M2-01.T4).

The adapters are the test-only plain folder beside the repository capability's contract tests, always, and the
adapter package QUORFEE_REPOSITORY_ADAPTER names, as CI names the reference adapter. Each is copied into a folder of
adapters made for the test, `repository/<name>/`, as quorfee finds them beside it.

Run: QUORFEE_CLI=/path/to/quorfee python -m unittest conformance/cli/test_repository_provisioning.py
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
CONTRACTS = HERE.parents[1] / "contracts"
_spec = importlib.util.spec_from_file_location("quorfee_cli_conformance", HERE / "test_cli.py")
_cli = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_cli)
write_release = _cli.write_release
COMMAND = _cli.COMMAND


def packages() -> dict[str, Path]:
    found = {"plain-folder": HERE.parent / "repository" / "plain-folder"}
    if os.environ.get("QUORFEE_REPOSITORY_ADAPTER"):
        found["named"] = Path(os.environ["QUORFEE_REPOSITORY_ADAPTER"]).resolve()
    return found


@unittest.skipUnless(COMMAND or os.environ.get("QUORFEE_REQUIRE_CLI") == "1", "QUORFEE_CLI isn't set")
class ProvisioningThroughAnAdapter(unittest.TestCase):
    def setUp(self):
        if not COMMAND:
            self.fail("QUORFEE_CLI isn't set, and CI needs these tests to run")
        self._tmp = tempfile.TemporaryDirectory()
        self.base = Path(self._tmp.name)
        self.release = write_release(self.base / "release", "1.0.0")
        self.cli_schema = json.loads((CONTRACTS / "cli" / "cli.schema.json").read_text(encoding="utf-8"))

    def tearDown(self):
        self._tmp.cleanup()

    def adapters(self, name: str, *chosen: tuple[str, Path]) -> Path:
        """A folder of adapters holding a copy of each package, under the label given. A copy whose label isn't the
        package's own name says it is example/<label>, so two copies of one package are two adapters."""
        folder = self.base / name
        for label, package in chosen:
            copy = folder / "repository" / label
            shutil.copytree(package, copy, ignore=shutil.ignore_patterns("test_*", "__pycache__"))
            if label != package.name and label not in ("named", "plain-folder"):
                declaration = json.loads((copy / "repository.json").read_text(encoding="utf-8"))
                declaration["package"]["id"] = f"example/{label}"
                (copy / "repository.json").write_text(json.dumps(declaration), encoding="utf-8")
        folder.mkdir(exist_ok=True)
        return folder

    def run_json(self, *args: str) -> tuple[int, dict]:
        # The command is the program under test, which the person running these tests names in QUORFEE_CLI, and
        # the arguments are this file's own. It runs from an argument list with no shell, so nothing is injected.
        done = subprocess.run(  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-audit
            [
                *COMMAND,
                "--json",
                *args,
            ],  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-tainted-env-args
            cwd=self.base,
            stdin=subprocess.DEVNULL,
            capture_output=True,
            text=True,
            encoding="utf-8",
            timeout=300,
            check=False,
        )
        output = json.loads(done.stdout)
        self.validate(output, self.cli_schema)
        return done.returncode, output

    def validate(self, document, schema, registry=None) -> None:
        try:
            import jsonschema
        except ImportError:
            if os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1":
                self.fail("jsonschema is not installed, and CI needs the schema checks to run")
            return
        if registry is None:
            jsonschema.Draft202012Validator(schema).validate(document)
        else:
            jsonschema.Draft202012Validator(schema, registry=registry).validate(document)

    def check_export(self, folder: Path) -> dict:
        history = json.loads((folder / "history.json").read_text(encoding="utf-8"))
        try:
            from referencing import Registry, Resource
        except ImportError:
            return history
        capability = CONTRACTS / "capabilities" / "repository"
        schemas = [
            json.loads((capability / n).read_text(encoding="utf-8"))
            for n in ("repository.schema.json", "history.schema.json")
        ]
        registry = Registry().with_resources((s["$id"], Resource.from_contents(s)) for s in schemas)
        self.validate(history, schemas[1], registry)
        return history

    def test_init_provisions_status_names_and_export_takes_it_all(self):
        for label, package in packages().items():
            with self.subTest(adapter=label):
                declaration = json.loads((package / "repository.json").read_text(encoding="utf-8"))
                adapter_id = declaration["package"]["id"]
                adapters = self.adapters(f"adapters-{label}", (label, package))
                suite = self.base / f"suite-{label}"
                code, output = self.run_json(
                    "--non-interactive", "init", "--repository", str(suite), "--name", "Example Suite",
                    "--bundle", str(self.release), "--adapters", str(adapters), "--by", "Sam Example",
                )  # fmt: skip
                self.assertEqual(code, 0, output)
                self.assertEqual(
                    output["repository"],
                    {"adapter": adapter_id, "name": declaration["package"]["name"], "installed": True},
                )
                profile = (suite / "profile.md").read_text(encoding="utf-8")
                self.assertIn(f'adapters:\n  repository: "{adapter_id}"\n', profile)
                self.assertEqual(output["profile"], "not-set-up")
                # M2-02: init writes profile/2, and check finds the profile valid against its contract.
                self.assertTrue(profile.startswith("---\nformat: profile/2\n"), profile)
                code, output = self.run_json("check", "--repository", str(suite), "--adapters", str(adapters))
                self.assertEqual((code, output["outcome"]), (0, "done"), output)

                code, output = self.run_json("status", "--repository", str(suite), "--adapters", str(adapters))
                self.assertEqual((code, output["outcome"]), (0, "done"), output)
                self.assertTrue(output["repository"]["installed"])

                code, output = self.run_json(
                    "status", "--repository", str(suite), "--adapters", str(self.adapters("empty"))
                )
                self.assertFalse(output["repository"]["installed"])
                self.assertTrue(any(adapter_id in n and "isn't installed" in n for n in output["notices"]), output)

                out = self.base / f"export-{label}"
                code, output = self.run_json(
                    "export", "--repository", str(suite), "--to", str(out), "--adapters", str(adapters)
                )
                self.assertEqual((code, output["command"], output["outcome"]), (0, "export", "done"), output)
                history = self.check_export(out)
                self.assertEqual(len(history["changes"]), 1)
                first = history["changes"][0]
                self.assertEqual(first["by"], {"kind": "person", "name": "Sam Example"})
                paths = {f["path"] for f in first["files"]}
                self.assertTrue({"suite.md", "profile.md", ".quorfee/bundle.json"} <= paths, paths)
                self.assertFalse(any(p.split("/")[0] in declaration.get("own-folders", []) for p in paths), paths)

                code, output = self.run_json(
                    "export", "--repository", str(suite), "--to", str(out), "--adapters", str(adapters)
                )
                self.assertEqual((code, output["outcome"]), (1, "refused"), output)

    def test_init_refuses_a_choice_it_can_not_make(self):
        plain = HERE.parent / "repository" / "plain-folder"
        two = self.adapters("two", ("one", plain), ("two", plain))
        suite = self.base / "refused"
        code, output = self.run_json(
            "--non-interactive",
            "init",
            "--repository",
            str(suite),
            "--bundle",
            str(self.release),
            "--adapters",
            str(two),
        )
        self.assertEqual((code, output["outcome"]), (1, "refused"), output)
        self.assertIn([p["code"] for p in output["problems"]], (["adapter-choice"],))
        self.assertFalse(suite.exists())

        one = self.adapters("one", ("plain", plain))
        code, output = self.run_json(
            "--non-interactive", "init", "--repository", str(suite), "--bundle", str(self.release),
            "--adapters", str(one), "--repository-adapter", "example/not-installed",
        )  # fmt: skip
        self.assertEqual([p["code"] for p in output["problems"]], ["adapter-not-installed"])
        self.assertFalse(suite.exists())

    def test_with_no_adapter_installed_the_suite_is_a_plain_folder_and_says_so(self):
        suite = self.base / "plain"
        code, output = self.run_json(
            "--non-interactive",
            "init",
            "--repository",
            str(suite),
            "--bundle",
            str(self.release),
            "--adapters",
            str(self.adapters("none")),
        )
        self.assertEqual(code, 0, output)
        self.assertNotIn("repository", output)
        self.assertTrue(any("history isn't kept" in n for n in output["notices"]), output)
        code, output = self.run_json(
            "export",
            "--repository",
            str(suite),
            "--to",
            str(self.base / "out"),
            "--adapters",
            str(self.adapters("none")),
        )
        self.assertEqual([p["code"] for p in output["problems"]], ["no-repository-adapter"])

    # M2-01.T4: the setup interview answered later, in a terminal, records the profile through the suite's adapter,
    # and doesn't ask for, or call uninstalled, the repository adapter the suite was made with.
    @unittest.skipUnless(os.name == "posix", "the interview needs a terminal, which this test makes with pty")
    def test_a_later_interview_records_the_profile_through_the_adapter(self):
        import pty

        flow = (CONTRACTS / "interview" / "setup.json").read_text(encoding="utf-8")
        release = write_release(
            self.base / "with-interview", "1.0.0", more={"/".join(("contracts", "interview", "setup.json")): flow}
        )
        for label, package in packages().items():
            with self.subTest(adapter=label):
                adapter_id = json.loads((package / "repository.json").read_text(encoding="utf-8"))["package"]["id"]
                adapters = self.adapters(f"interview-{label}", (label, package))
                suite = self.base / f"interviewed-{label}"
                flags = ("--repository", str(suite), "--adapters", str(adapters), "--by", "Sam Example")
                code, output = self.run_json(
                    "--non-interactive", "init", "--name", "Example Suite", "--bundle", str(release), *flags
                )
                self.assertEqual((code, output["profile"]), (0, "not-set-up"), output)

                # An individual, on the web, with the look and feel left to ask later.
                main, terminal = pty.openpty()
                try:
                    os.write(main, b"2\n1\n\n")
                    # The command is the program under test, named in QUORFEE_CLI, run from an argument list with no
                    # shell, so nothing is injected.
                    done = subprocess.run(  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-audit
                        [
                            *COMMAND,
                            "--json",
                            "interview",
                            *flags,
                        ],  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-tainted-env-args
                        cwd=self.base,
                        stdin=terminal,
                        capture_output=True,
                        text=True,
                        encoding="utf-8",
                        timeout=300,
                        check=False,
                    )
                finally:
                    os.close(terminal)
                    os.close(main)
                output = json.loads(done.stdout)
                self.validate(output, self.cli_schema)
                self.assertEqual((done.returncode, output["outcome"], output["profile"]), (0, "done", "set-up"), output)
                self.assertNotIn("Where should I keep your apps?", done.stderr)
                self.assertFalse(any("No adapter for repository" in n for n in output["notices"]), output)
                self.assertTrue(
                    any(adapter_id in n and "moves the whole history" in n for n in output["notices"]), output
                )
                profile = (suite / "profile.md").read_text(encoding="utf-8")
                self.assertIn(f'adapters:\n  repository: "{adapter_id}"\n', profile)

                out = self.base / f"interview-export-{label}"
                code, output = self.run_json("export", "--to", str(out), *flags[:4])
                self.assertEqual(code, 0, output)
                changes = self.check_export(out)["changes"]
                self.assertEqual(len(changes), 2, changes)
                self.assertEqual(changes[1]["by"], {"kind": "person", "name": "Sam Example"})
                self.assertEqual([f["path"] for f in changes[1]["files"]], ["profile.md"])

    def test_apps_inside_standalone_and_moved_out_with_their_history(self):
        for label, package in packages().items():
            with self.subTest(adapter=label):
                adapters = self.adapters(f"apps-{label}", (label, package))
                root = self.base / f"apps-{label}"
                suite = root / "suite"
                flags = ("--adapters", str(adapters), "--by", "Sam Example")
                code, output = self.run_json(
                    "--non-interactive", "init", "--repository", str(suite), "--name", "Example Suite",
                    "--bundle", str(self.release), *flags,
                )  # fmt: skip
                self.assertEqual(code, 0, output)

                code, output = self.run_json("init", "--app", "--repository", str(suite), "--name", "Golf Club", *flags)
                self.assertEqual((code, output["outcome"]), (0, "done"), output)
                self.assertEqual(
                    {k: output["app"][k] for k in ("id", "suiteVersion", "where")},
                    {"id": "golf-club", "suiteVersion": "0.1.0", "where": "inside"},
                )

                tennis = root / "tennis"
                code, output = self.run_json(
                    "init", "--app", "--suite", str(suite), "--repository", str(tennis), "--name", "Tennis", *flags
                )
                self.assertEqual((code, output["app"]["where"]), (0, "standalone"), output)
                self.assertTrue((tennis / ".quorfee" / "inherited" / "inherited.json").is_file())

                code, output = self.run_json("check", "--repository", str(tennis), "--adapters", str(adapters))
                self.assertEqual((code, output["outcome"]), (0, "done"), output)

                golf = root / "golf"
                code, output = self.run_json(
                    "move-app", "--repository", str(suite), "--id", "golf-club", "--to", str(golf), *flags
                )
                self.assertEqual((code, output["command"], output["outcome"]), (0, "move-app", "done"), output)
                self.assertFalse((suite / "apps" / "golf-club").exists())

                code, output = self.run_json("status", "--repository", str(suite), "--adapters", str(adapters))
                self.assertEqual(
                    [(a["id"], a["where"], a["suiteVersion"], a["location"]) for a in output["apps"]],
                    [("golf-club", "standalone", "0.1.0", "../golf"), ("tennis", "standalone", "0.1.0", "../tennis")],
                )

                out = root / "golf-history"
                code, output = self.run_json(
                    "export", "--repository", str(golf), "--to", str(out), "--adapters", str(adapters)
                )
                self.assertEqual(code, 0, output)
                whys = [c["why"] for c in self.check_export(out)["changes"]]
                self.assertEqual(whys[0], "Add the app Golf Club.")
                self.assertTrue(whys[-1].startswith("Pin Example Suite version 0.1.0"), whys)

                code, output = self.run_json("check", "--repository", str(golf), "--adapters", str(adapters))
                self.assertEqual((code, output["outcome"]), (0, "done"), output)

    def test_a_new_suite_version_reaches_each_app_through_its_gate(self):
        gate = (
            '---\nformat: responsibility/1\nid: "approve-app-change"\nname: "Approve an app change"\n---\n\nDecides.\n'
        )
        for label, package in packages().items():
            with self.subTest(adapter=label):
                adapters = self.adapters(f"updates-{label}", (label, package))
                root = self.base / f"updates-{label}"
                suite = root / "suite"
                (suite / "responsibilities").mkdir(parents=True)
                (suite / "responsibilities" / "approve-app-change.md").write_text(gate, encoding="utf-8")
                flags = ("--adapters", str(adapters), "--by", "Sam Example")
                code, output = self.run_json(
                    "--non-interactive", "init", "--repository", str(suite), "--name", "Example Suite",
                    "--bundle", str(self.release), *flags,
                )  # fmt: skip
                self.assertEqual(code, 0, output)
                self.run_json("init", "--app", "--repository", str(suite), "--name", "First App", *flags)
                other = root / "second-app"
                self.run_json(
                    "init", "--app", "--suite", str(suite), "--repository", str(other), "--name", "Second App", *flags
                )

                code, output = self.run_json("update", "--offer", "--repository", str(suite), *flags)
                self.assertEqual((code, output["outcome"]), (0, "unchanged"), output)

                # Publish 0.2.0 with a new rule, recorded through the adapter as a person would.
                text = (suite / "suite.md").read_text(encoding="utf-8").replace('version: "0.1.0"', 'version: "0.2.0"')
                (suite / "suite.md").write_text(text, encoding="utf-8")
                (suite / "rules" / "be-kind.md").write_text('---\nid: "be-kind"\n---\n# Be kind\n', encoding="utf-8")
                self.record(package, suite, ["suite.md", "rules/be-kind.md"])

                code, output = self.run_json("status", "--repository", str(suite), "--adapters", str(adapters))
                self.assertEqual(
                    [a.get("update") for a in output["apps"]],
                    ["Taking suite version 0.2.0 would add 1 rule (be-kind)."] * 2,
                    output,
                )

                code, output = self.run_json("update", "--offer", "--repository", str(suite), *flags)
                self.assertEqual((code, output["outcome"]), (0, "done"), output)
                self.assertEqual(
                    [(o["app"], o["change"]) for o in output["offers"]], [("first-app", "0001"), ("second-app", "0001")]
                )

                for app in (suite / "apps" / "first-app", other):
                    code, output = self.run_json("update", "--apply", "0001", "--repository", str(app), *flags)
                    self.assertEqual([p["code"] for p in output["problems"]], ["not-approved"], output)
                    approve = ("change", "--approve", "0001", "--repository", str(app))
                    code, output = self.run_json(*approve, "--by", "Sam Example", "--adapters", str(root / "none"))
                    self.assertEqual([p["code"] for p in output["problems"]], ["adapter-not-installed"], output)
                    code, output = self.run_json(*approve, *flags)
                    self.assertEqual(code, 0, output)
                    self.assertTrue(any("through the repository adapter" in n for n in output["notices"]), output)
                    # With a trailing separator, as tab completion writes a folder.
                    slashed = str(app) + os.sep
                    code, output = self.run_json("update", "--apply", "0001", "--repository", slashed, *flags)
                    self.assertEqual((code, output["app"]["suiteVersion"]), (0, "0.2.0"), output)

                code, output = self.run_json("status", "--repository", str(suite), "--adapters", str(adapters))
                self.assertEqual([(a["suiteVersion"], a.get("update")) for a in output["apps"]], [("0.2.0", None)] * 2)
                for repository in (suite, other):
                    code, output = self.run_json("check", "--repository", str(repository), "--adapters", str(adapters))
                    self.assertEqual((code, output["outcome"]), (0, "done"), output)

    def test_a_suite_moves_to_another_adapter_through_a_suite_level_change(self):
        gate = '---\nformat: responsibility/1\nid: "approve-suite-change"\nname: "Approve a suite change"\n---\n\nDecides.\n'
        source = packages().get("named", packages()["plain-folder"])
        source_id = json.loads((source / "repository.json").read_text(encoding="utf-8"))["package"]["id"]
        label = "named" if "named" in packages() else "plain-folder"
        adapters = self.adapters("moving", (label, source), ("second", packages()["plain-folder"]))
        suite = self.base / "moving-suite"
        (suite / "responsibilities").mkdir(parents=True)
        (suite / "responsibilities" / "approve-suite-change.md").write_text(gate, encoding="utf-8")
        flags = ("--adapters", str(adapters), "--by", "Sam Example")
        code, output = self.run_json(
            "--non-interactive", "init", "--repository", str(suite), "--name", "Example Suite",
            "--bundle", str(self.release), "--repository-adapter", source_id, *flags,
        )  # fmt: skip
        self.assertEqual(code, 0, output)

        moved = self.base / "moved-suite"
        code, output = self.run_json(
            "move-suite", "--propose", "--repository-adapter", "example/second", "--repository", str(suite), *flags
        )
        self.assertEqual(
            (code, output["change"]["title"]), (0, "Move the suite to the repository adapter example/second")
        )
        change = output["change"]["id"]
        apply = ("move-suite", "--apply", change, "--to", str(moved) + os.sep, "--repository", str(suite), *flags)
        code, output = self.run_json(*apply)
        self.assertEqual([p["code"] for p in output["problems"]], ["not-approved"], output)
        code, output = self.run_json("change", "--approve", change, "--repository", str(suite), *flags)
        self.assertEqual(code, 0, output)
        code, output = self.run_json(*apply)
        self.assertEqual((code, output["outcome"]), (0, "done"), output)
        # Compared resolved, since Windows may give the temporary folder by its short name.
        self.assertEqual(Path(output["location"]).resolve(), moved.resolve(), output)

        code, output = self.run_json("status", "--repository", str(moved), "--adapters", str(adapters))
        self.assertEqual(output["repository"]["adapter"], "example/second", output)
        code, output = self.run_json("status", "--repository", str(suite), "--adapters", str(adapters))
        self.assertEqual(output["repository"]["adapter"], source_id, output)
        code, output = self.run_json("check", "--repository", str(moved), "--adapters", str(adapters))
        self.assertEqual((code, output["outcome"]), (0, "done"), output)
        code, output = self.run_json(
            "change", "--propose", "--title", "Carry on", "--why", "The history carries on.", "--affects", "rules/x.md",
            "--gate", "approve-suite-change", "--repository", str(moved), *flags,
        )  # fmt: skip
        self.assertTrue(any("example/second" in n for n in output["notices"]), output)

    def record(self, package: Path, repository: Path, paths: list[str]) -> None:
        """Records files as they are in the folder, through the adapter's own program, as a person would."""
        files = [
            {"path": p, "action": "write", "encoding": "utf-8", "content": (repository / p).read_text(encoding="utf-8")}
            for p in paths
        ]
        request = {
            "protocol": "1.0",
            "capability": "repository",
            "operation": "record",
            "input": {"by": {"kind": "person", "name": "Sam Example"}, "why": "Publish 0.2.0.", "files": files},
        }
        # The adapter is this repository's own, run with this Python from an argument list with no shell.
        done = subprocess.run(  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-audit
            [sys.executable, str(package / "adapter.py")],
            cwd=repository,
            input=json.dumps(request).encode(),
            capture_output=True,
            timeout=120,
            check=False,
        )
        self.assertEqual(json.loads(done.stdout)["status"], "done", done.stderr)


if __name__ == "__main__":
    unittest.main()
