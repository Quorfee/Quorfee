# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Conformance tests for the `quorfee` command line, driven only through its contract (contracts/cli).

They treat the tool as a black box: they run the built program, and check its exit codes, its --json output
against contracts/cli/cli.schema.json, and the suite repository it leaves against the bundle and suite
contracts. They build their own bundle releases from the bundle contract, so they need nothing from the
core's source. A rewrite of the core in any language is proved by passing them untouched (ADR 0001, rule 5).

Run:   QUORFEE_CLI=/path/to/quorfee python -m unittest conformance/cli/test_cli.py
       QUORFEE_CLI may hold a command with arguments, such as "dotnet /path/to/quorfee.dll".
       Without QUORFEE_CLI the tests are skipped, unless QUORFEE_REQUIRE_CLI=1, as CI sets.
       The schema checks need jsonschema; QUORFEE_REQUIRE_JSONSCHEMA=1 makes them fail without it.

Standard library only, apart from jsonschema.
"""

from __future__ import annotations

import hashlib
import json
import os
import re
import shlex
import subprocess
import tempfile
import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
CLI_CONTRACT = REPO / "contracts" / "cli"
COMMAND = shlex.split(os.environ.get("QUORFEE_CLI", ""), posix=os.name != "nt")
RUNTIME_TERMS = re.compile(r"Exception|System\.|\.NET|dotnet|stack trace|   at ", re.IGNORECASE)


def canonical(value) -> bytes:
    """RFC 8785 canonical JSON for the values a test manifest holds: ASCII keys, strings and small integers."""
    return json.dumps(value, sort_keys=True, separators=(",", ":"), ensure_ascii=False).encode("utf-8")


def write_release(
    folder: Path, version: str, bundle_id: str = "quorfee", extra: str = "", more: dict[str, str] | None = None
) -> Path:
    """A small, valid bundle release, made exactly as the bundle contract says, holding `more` files too."""
    # Paths are joined here, not written whole: the bundle's folder names stand for folders in a bundle, never
    # for Quorfee's own areas, which conformance tests don't depend on (ADR 0008).
    files = {
        "/".join(("contracts", "LICENSE")): "A licence text\n",
        "/".join(("roles", "example-role.md")): f"---\nformat: role/1\n---\n# Example role, as in {version}\n{extra}",
        "/".join(("skills", "example-skill", "skill.md")): "# Example skill\n",
        "/".join(("workflows", "example-workflow.md")): "# Example workflow\n",
        "/".join(("templates", "example-template.md")): "# Example template\n",
        **(more or {}),
    }
    listed = []
    for path in sorted(files, key=lambda p: p.encode("utf-8")):
        target = folder / path
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(files[path].encode("utf-8"))
        listed.append({"path": path, "sha256": hashlib.sha256(files[path].encode("utf-8")).hexdigest()})
    manifest = {"format": "bundle/1", "id": bundle_id, "version": version, "formats": {"bundle": 1}, "files": listed}
    manifest["integrity"] = {"sha256": hashlib.sha256(canonical(manifest)).hexdigest()}
    (folder / "bundle.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8", newline="\n")
    return folder


def check_installation(test: unittest.TestCase, repository: Path) -> dict:
    """The bundle contract's three conditions for a valid installation, checked independently of the tool."""
    root = repository / ".quorfee"
    manifest = json.loads((root / "bundle.json").read_text(encoding="utf-8"))
    test.assertEqual(
        manifest["integrity"]["sha256"],
        hashlib.sha256(canonical({k: v for k, v in manifest.items() if k != "integrity"})).hexdigest(),
    )
    listed = {f["path"]: f["sha256"] for f in manifest["files"]}
    for path, digest in listed.items():
        test.assertEqual(hashlib.sha256((root / path).read_bytes()).hexdigest(), digest, path)
    on_disk = {
        p.relative_to(root).as_posix()
        for folder in ("contracts", "roles", "skills", "workflows", "templates")
        if (root / folder).is_dir()
        for p in (root / folder).rglob("*")
        if p.is_file()
    }
    test.assertEqual(on_disk, set(listed))
    return manifest


GATE = "approve-example-change"


def write_gate(suite: Path) -> None:
    """Gives a suite a responsibility its Changes can name as their gate, as the responsibility contract says."""
    folder = suite / "responsibilities"
    folder.mkdir(parents=True, exist_ok=True)
    text = f'---\nformat: responsibility/1\nid: "{GATE}"\nname: "Approve an example change"\n---\n\nDecides Changes.\n'
    (folder / f"{GATE}.md").write_text(text, encoding="utf-8", newline="\n")


def front_matter(text: str) -> dict[str, str]:
    """The flat front matter of a document `quorfee init` writes: `key: value`, values plain or double-quoted."""
    lines = text.split("\n")
    assert lines[0] == "---", "no front matter"
    fields = {}
    for line in lines[1 : lines.index("---", 1)]:
        key, value = line.split(": ", 1)
        fields[key] = json.loads(value) if value.startswith('"') else value
    return fields


@unittest.skipUnless(COMMAND or os.environ.get("QUORFEE_REQUIRE_CLI") == "1", "QUORFEE_CLI isn't set")
class TheCommandLine(unittest.TestCase):
    def setUp(self):
        if not COMMAND:
            self.fail("QUORFEE_CLI isn't set, and CI needs these tests to run")
        self._tmp = tempfile.TemporaryDirectory()
        self.base = Path(self._tmp.name)
        self.schema = json.loads((CLI_CONTRACT / "cli.schema.json").read_text(encoding="utf-8"))

    def tearDown(self):
        self._tmp.cleanup()

    def run_cli(self, *args: str) -> subprocess.CompletedProcess:
        if "init" in args and "--bundle" in args and not any(a.startswith("--adapters") for a in args):
            # These tests are of a suite repository that is a plain folder. A package may ship repository adapters
            # beside the program, which init would provision with, so they name an empty folder of adapters instead.
            # Provisioning through an adapter is tested in test_repository_provisioning.py.
            (self.base / "no-adapters").mkdir(exist_ok=True)
            args = (*args, "--adapters", str(self.base / "no-adapters"))
        # The command is the program under test, which the person running these tests names in QUORFEE_CLI, and
        # the arguments are this file's own. It runs from an argument list with no shell, so nothing is injected.
        result = subprocess.run(  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-audit
            [  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-tainted-env-args
                *COMMAND,
                *args,
            ],
            cwd=self.base,
            stdin=subprocess.DEVNULL,
            capture_output=True,
            text=True,
            encoding="utf-8",
            timeout=120,
        )
        self.assertIsNone(RUNTIME_TERMS.search(result.stdout), result.stdout)
        self.assertIsNone(RUNTIME_TERMS.search(result.stderr), result.stderr)
        return result

    def run_json(self, *args: str) -> tuple[int, dict]:
        result = self.run_cli("--json", *args)
        self.assertTrue(result.stdout.endswith("\n"), result.stdout)
        output = json.loads(result.stdout)
        self.validate(output)
        return result.returncode, output

    def validate(self, document: dict, schema: dict | None = None) -> None:
        try:
            import jsonschema
        except ImportError:
            if os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1":
                self.fail("jsonschema is not installed, and CI needs the schema checks to run")
            return
        jsonschema.Draft202012Validator(schema or self.schema).validate(document)

    def codes(self, output: dict) -> list[str]:
        return [p["code"] for p in output["problems"]]

    # M1-02.V1, the part that runs on one machine: empty folder to a valid suite repository, then status and
    # upgrade succeed, and --help lists every flag. M1-02.T2 runs it on all three operating systems.
    def test_empty_folder_to_a_valid_suite_repository_then_status_and_upgrade(self):
        first = write_release(self.base / "r1", "1.0.0")
        newer = write_release(self.base / "r2", "1.1.0")
        (self.base / "suite").mkdir()

        code, output = self.run_json("--non-interactive", "init", "--repository", "suite", "--bundle", str(first))
        self.assertEqual((code, output["outcome"]), (0, "done"), output)
        manifest = check_installation(self, self.base / "suite")
        self.assertEqual(output["bundle"]["integrity"], manifest["integrity"]["sha256"])
        suite = front_matter((self.base / "suite" / "suite.md").read_text(encoding="utf-8"))
        self.assertEqual(suite, {"format": "suite/1", "id": "suite", "name": "suite", "version": "0.1.0"})
        suite_schema = REPO / "contracts" / "suite" / "suite.schema.json"
        self.validate(suite, json.loads(suite_schema.read_text(encoding="utf-8")))
        self.assertEqual(output["suite"], {"id": "suite", "name": "suite", "version": "0.1.0"})
        for folder in (
            "rules",
            "roles",
            "responsibilities",
            "skills",
            "workflows",
            "theme",
            "changes",
            "decisions",
            "apps",
        ):
            self.assertTrue((self.base / "suite" / folder).is_dir(), folder)
        self.assertTrue((self.base / "suite" / "profile.md").is_file())
        self.assertEqual(output["profile"], "not-set-up")

        code, output = self.run_json("status", "--repository", "suite")
        self.assertEqual((code, output["outcome"], output["problems"]), (0, "done", []))
        self.assertTrue(output["bundle"]["valid"])

        code, output = self.run_json("upgrade", "--repository", "suite", "--bundle", str(newer))
        self.assertEqual((code, output["outcome"]), (0, "done"), output)
        self.assertEqual(check_installation(self, self.base / "suite")["version"], "1.1.0")
        self.assertTrue(output["bundle"]["canRollBack"])

        code, output = self.run_json("upgrade", "--repository", "suite", "--roll-back")
        self.assertEqual((code, output["outcome"]), (0, "done"), output)
        self.assertEqual(check_installation(self, self.base / "suite")["integrity"], manifest["integrity"])

    def test_help_lists_every_flag_the_contract_names(self):
        contract = (CLI_CONTRACT / "README.md").read_text(encoding="utf-8")
        flags = set(re.findall(r"`(--[a-z][a-z-]*|-h)", contract))
        self.assertGreater(len(flags), 10)
        result = self.run_cli("--help")
        self.assertEqual(result.returncode, 0)
        for flag in sorted(flags):
            self.assertRegex(result.stdout, re.escape(flag) + r"(?![a-z-])", flag)
        for command in ("init", "status", "upgrade", "change", "log", "chat"):
            self.assertIn(command, result.stdout)

    def test_version(self):
        result = self.run_cli("--version")
        self.assertEqual(result.returncode, 0)
        self.assertRegex(result.stdout, r"^quorfee \S+\r?\n$")

    def test_text_output_by_default(self):
        result = self.run_cli(
            "--non-interactive", "init", "--repository", "s", "--bundle", str(write_release(self.base / "r", "1.0.0"))
        )
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        self.assertNotIn("{", result.stdout.splitlines()[0])

    def test_installing_twice_is_refused_and_changes_nothing(self):
        release = write_release(self.base / "r", "1.0.0")
        self.run_json("init", "--repository", "s", "--bundle", str(release))
        before = {p: p.stat().st_mtime_ns for p in (self.base / "s").rglob("*")}
        code, output = self.run_json("init", "--repository", "s", "--bundle", str(release))
        self.assertEqual((code, output["outcome"]), (1, "refused"))
        self.assertIn("already-a-suite", self.codes(output))
        self.assertEqual(before, {p: p.stat().st_mtime_ns for p in (self.base / "s").rglob("*")})

    def test_a_tampered_release_is_refused_and_nothing_is_written(self):
        release = write_release(self.base / "r", "1.0.0")
        with release.joinpath("roles", "example-role.md").open("a", encoding="utf-8") as f:
            f.write("tampered\n")
        code, output = self.run_json("init", "--repository", "s", "--bundle", str(release))
        self.assertEqual((code, output["outcome"]), (1, "refused"))
        self.assertFalse((self.base / "s").exists())

    def test_upgrading_to_an_earlier_version_is_refused(self):
        self.run_json("init", "--repository", "s", "--bundle", str(write_release(self.base / "r1", "1.0.0")))
        code, output = self.run_json(
            "upgrade", "--repository", "s", "--bundle", str(write_release(self.base / "r0", "0.9.0"))
        )
        self.assertEqual((code, output["outcome"]), (1, "refused"))
        self.assertEqual(check_installation(self, self.base / "s")["version"], "1.0.0")

    def test_a_damaged_installation_shows_in_status_and_reinstall_repairs_it(self):
        release = write_release(self.base / "r", "1.0.0")
        self.run_json("init", "--repository", "s", "--bundle", str(release))
        with (self.base / "s" / ".quorfee" / "skills" / "example-skill" / "skill.md").open("a", encoding="utf-8") as f:
            f.write("edited by hand\n")
        code, output = self.run_json("status", "--repository", "s")
        self.assertEqual((code, output["outcome"]), (1, "problems"))
        self.assertFalse(output["bundle"]["valid"])
        code, output = self.run_json("upgrade", "--repository", "s", "--reinstall", "--bundle", str(release))
        self.assertEqual((code, output["outcome"]), (0, "done"), output)
        check_installation(self, self.base / "s")

    def test_status_of_a_folder_that_isnt_a_suite(self):
        (self.base / "plain").mkdir()
        code, output = self.run_json("status", "--repository", "plain")
        self.assertEqual((code, output["outcome"]), (1, "problems"))
        self.assertIn("not-a-suite", self.codes(output))

    # M2-01.T2: the interview asks questions, so without a terminal it is refused and the placeholder stays.
    def test_interview_without_a_terminal_is_refused_and_changes_nothing(self):
        release = write_release(self.base / "r1", "1.0.0")
        (self.base / "suite").mkdir()
        self.run_json("--non-interactive", "init", "--repository", "suite", "--bundle", str(release))
        before = (self.base / "suite" / "profile.md").read_bytes()

        code, output = self.run_json("interview", "--repository", "suite")

        self.assertEqual((code, output["outcome"], output["command"]), (1, "refused", "interview"), output)
        self.assertEqual(self.codes(output), ["needs-a-terminal"])
        self.assertEqual((self.base / "suite" / "profile.md").read_bytes(), before)

    def test_a_command_line_that_isnt_usable_is_exit_2(self):
        for args in (
            ["build"],
            ["status", "--bundle", "x"],
            ["init", "--name"],
            ["upgrade", "--roll-back", "--reinstall"],
            [],
        ):
            code, output = self.run_json(*args)
            self.assertEqual((code, output["outcome"]), (2, "usage"), args)

    def propose(self, suite: Path, title: str, affects: str) -> tuple[int, dict]:
        return self.run_json(
            "change", "--repository", str(suite), "--propose", "--title", title, "--why", "Because it was asked for.",
            "--affects", affects, "--gate", GATE, "--by", "Example Owner",
        )  # fmt: skip

    # M2-06.V1, the command line half: change a profile and a rule, then find both in the log.
    def test_a_profile_change_and_a_rule_change_are_recorded_and_found_in_the_log(self):
        suite = self.base / "suite"
        write_gate(suite)
        code, rule = self.propose(suite, "Turn on the review rule", "rules/review.md")
        self.assertEqual((code, rule["outcome"]), (0, "done"), rule)
        code, profile = self.propose(suite, "Publish weekly", "profile.md")
        self.assertEqual((code, profile["outcome"]), (0, "done"), profile)
        for identifier in ("0001", "0002"):
            code, approved = self.run_json(
                "change", "--repository", str(suite), "--approve", identifier, "--by", "Owner"
            )
            self.assertEqual((code, approved["change"]["status"]), (0, "approved"), approved)

        code, log = self.run_json("log", "--repository", str(suite))
        self.assertEqual((code, log["outcome"]), (0, "done"), log)
        self.assertEqual(
            [(e["id"], e["event"], e["title"]) for e in log["entries"]],
            [
                ("0001", "proposed", "Turn on the review rule"),
                ("0002", "proposed", "Publish weekly"),
                ("0001", "approved", "Turn on the review rule"),
                ("0002", "approved", "Publish weekly"),
            ],
        )
        lines = (suite / "decisions" / "log.jsonl").read_bytes().split(b"\n")
        self.assertEqual(lines[-1], b"", "every line of the log ends with a line feed")
        previous = None
        # A decision-log/2 line keeps no path: the record is found by its kind and id, as log shows.
        for line, shown in zip(lines[:-1], log["entries"], strict=True):
            entry = json.loads(line)
            self.assertEqual(canonical(entry), line, "each line is canonical JSON")
            self.assertEqual((entry["format"], entry["previous"]), ("decision-log/2", previous))
            self.assertNotIn("path", entry)
            previous = hashlib.sha256(line).hexdigest()
            record = (suite / shown["path"]).read_bytes().replace(b"\r\n", b"\n")
            if entry["event"] == "approved":
                self.assertEqual(entry["sha256"], hashlib.sha256(record).hexdigest())

    # M2-06.V2, through the command line: edit one entry and delete another, and log reports both.
    def test_tampering_with_the_log_is_reported(self):
        suite = self.base / "suite"
        write_gate(suite)
        for i in range(1, 6):
            self.assertEqual(self.propose(suite, f"Change number {i}", "profile.md")[0], 0)
        path = suite / "decisions" / "log.jsonl"
        lines = path.read_text(encoding="utf-8").splitlines()
        lines[1] = lines[1].replace('"by":"Example Owner"', '"by":"Someone Else"')
        del lines[3]
        path.write_text("".join(line + "\n" for line in lines), encoding="utf-8", newline="\n")

        code, log = self.run_json("log", "--repository", str(suite))
        self.assertEqual((code, log["outcome"]), (1, "problems"))
        messages = [p["message"] for p in log["problems"] if p["code"] == "log-chain-broken"]
        self.assertTrue(any(m.startswith("Line 3 ") for m in messages), log["problems"])
        self.assertIn("log-sequence-broken", self.codes(log))
        code, refused = self.propose(suite, "On top of a broken log", "profile.md")
        self.assertEqual((code, refused["outcome"]), (1, "refused"))

    # M2-06.V4, the command line half: propose and accept a decision, supersede it with a second, and find every step.
    def test_a_decision_is_recorded_superseded_and_found_in_the_log(self):
        suite = self.base / "suite"
        write_gate(suite)
        steps = [
            ("--propose", "--title", "Plain text", "--gate", GATE, "--by", "example-writer"),
            ("--accept", "0001", "--by", "Example Owner"),
            (
                "--propose",
                "--title",
                "Plain text by year",
                "--gate",
                GATE,
                "--by",
                "example-writer",
                "--supersedes",
                "0001",
            ),
            ("--accept", "0002", "--by", "Example Owner"),
        ]
        for step in steps:
            code, output = self.run_json("decision", "--repository", str(suite), *step)
            self.assertEqual((code, output["outcome"]), (0, "done"), output)
        self.assertEqual(output["decision"]["supersedes"], ["0001"])

        code, log = self.run_json("log", "--repository", str(suite), "--record", "decision")
        self.assertEqual((code, log["outcome"]), (0, "done"), log)
        self.assertEqual(
            [(e["id"], e["event"]) for e in log["entries"]],
            [
                ("0001", "proposed"),
                ("0001", "accepted"),
                ("0002", "proposed"),
                ("0002", "accepted"),
                ("0001", "superseded"),
            ],
        )
        old = front_matter(next((suite / "decisions").glob("0001-*.md")).read_text(encoding="utf-8"))
        self.assertEqual((old["status"], old["superseded-by"]), ("superseded", "0002"))

    def test_what_this_version_doesnt_have_is_exit_4(self):
        code, output = self.run_json("chat")
        self.assertEqual((code, output["outcome"]), (4, "not-available"))

    def test_an_app_needs_a_suite_to_inherit_from(self):
        code, output = self.run_json("init", "--app", "--name", "Golf Club", "--repository", str(self.base / "nowhere"))
        self.assertEqual((code, output["outcome"]), (1, "refused"), output)
        self.assertEqual([p["code"] for p in output["problems"]], ["not-a-suite"])
        self.assertFalse((self.base / "nowhere").exists())

    def test_a_name_in_any_script_is_kept_as_written(self):
        release = write_release(self.base / "r", "1.0.0")
        name = 'Équipe "Nord" & Süd'
        code, output = self.run_json("init", "--repository", "s", "--name", name, "--bundle", str(release))
        self.assertEqual((code, output["suite"]["name"], output["suite"]["id"]), (0, name, "quipe-nord-s-d"))
        self.assertEqual(front_matter((self.base / "s" / "suite.md").read_text(encoding="utf-8"))["name"], name)

    def test_the_contracts_worked_example_meets_its_schema(self):
        self.validate(json.loads((CLI_CONTRACT / "examples" / "status.json").read_text(encoding="utf-8")))


if __name__ == "__main__":
    unittest.main()
