# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Tests for the repository capability and the inheritance contracts (M2-07.T1): contracts/capabilities/repository/,
contracts/app/ and the `apps` field of contracts/suite/.

Checks that each schema is a well-formed JSON Schema document, that the worked examples meet the schemas and the
rules the schemas can't express, and that those rules, as written here, catch what they are meant to catch: a
neutral history export with a missing or extra file, or a change before its parent; and an inherited copy's stamp
that is unsorted or whose integrity hash no longer matches. If the `jsonschema` package is installed, the examples
are also validated against the schemas, and the schemas are shown to refuse bad documents. Without it those tests
are skipped, except where QUORFEE_REQUIRE_JSONSCHEMA=1, as in CI, which installs a pinned jsonschema so they always
run there.

The checks here are a test of the contracts and their examples, not Quorfee's implementation of the rules, which
is M2-07.T2's, nor an adapter's, which the capability's contract tests check (M2-07.V1).

Run: python -m unittest scripts/contracts/test_repository_contract.py
"""

from __future__ import annotations

import copy
import hashlib
import json
import os
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
REPOSITORY = ROOT / "contracts" / "capabilities" / "repository"
APP = ROOT / "contracts" / "app"
SUITE = ROOT / "contracts" / "suite"
HISTORY = REPOSITORY / "examples" / "history"
OPERATIONS = ["read", "history", "record", "propose", "proposals", "accept", "withdraw", "access", "export", "import"]
OPTIONAL = ["purge"]  # optional operations of this minor version (M2-09.T1, ADR 0013)
INHERITED_KINDS = ("rules/", "roles/", "responsibilities/", "skills/", "workflows/", "theme/", ".quorfee/")
TECHNOLOGY = re.compile(r"\b(git|github|gitlab|mercurial|subversion|svn|commit|commits|branch|branches)\b", re.I)


def load(path: Path):
    return json.loads(path.read_text(encoding="utf-8"))


def front_matter(path: Path) -> dict:
    """The front matter of an example: `key: value` lines, each value plain or double-quoted."""
    lines = path.read_text(encoding="utf-8").split("\n")
    assert lines[0] == "---", f"{path.name}: no front matter"
    fields = {}
    for line in lines[1 : lines.index("---", 1)]:
        key, value = line.split(": ", 1)
        fields[key] = json.loads(value) if value[:1] == '"' else value
    return fields


def canonical(value) -> bytes:
    """RFC 8785 canonical JSON for the stamps here: their values are only strings, objects and arrays, and their
    keys plain ASCII, so sorted keys, no spaces and JSON's own string escapes are the whole of the canonical form."""
    return json.dumps(value, sort_keys=True, separators=(",", ":"), ensure_ascii=False).encode("utf-8")


def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def history_problems(doc: dict, stored: dict[str, bytes]) -> list[str]:
    """The neutral history format's rules the schema can't express (README, "The neutral history format")."""
    problems = []
    seen: set[str] = set()
    last_time = ""
    for i, change in enumerate(doc["changes"]):
        if change["id"] in seen:
            problems.append(f"change {change['id']} is listed twice")
        if i == 0 and change["parents"]:
            problems.append("the first change has parents")
        if i > 0 and not change["parents"]:
            problems.append(f"change {change['id']} has no parent")
        for parent in change["parents"]:
            if parent not in seen:
                problems.append(f"change {change['id']} comes before its parent {parent}")
        if change["time"] < last_time:
            problems.append(f"change {change['id']} goes back in time")
        last_time = change["time"]
        seen.add(change["id"])
    proposals = {p["id"]: p for p in doc["proposals"]}
    if len(proposals) != len(doc["proposals"]):
        problems.append("a proposal is listed twice")
    accepted_by: dict[str, int] = {}
    for change in doc["changes"]:
        if "accepted" in change:
            pid = change["accepted"]["proposal"]
            accepted_by[pid] = accepted_by.get(pid, 0) + 1
            if proposals.get(pid, {}).get("state") != "accepted":
                problems.append(f"change {change['id']} names {pid}, which isn't an accepted proposal")
    for pid, proposal in proposals.items():
        if proposal["state"] == "accepted" and accepted_by.get(pid) != 1:
            problems.append(f"accepted proposal {pid} isn't named by exactly one change")
        if proposal["base"] not in seen:
            problems.append(f"proposal {pid}'s base {proposal['base']} isn't a change")
    named = {f["sha256"] for item in doc["changes"] + doc["proposals"] for f in item["files"] if "sha256" in f}
    for h in sorted(named - stored.keys()):
        problems.append(f"files/{h} is missing")
    for h in sorted(stored.keys() - named):
        problems.append(f"files/{h} isn't named by any change or proposal")
    for h, data in stored.items():
        if sha256(data) != h:
            problems.append(f"files/{h} doesn't hash to its name")
    return problems


def stored_files() -> dict[str, bytes]:
    return {p.name: p.read_bytes() for p in (HISTORY / "files").iterdir()}


def stamp_problems(stamp: dict, contents: dict[str, bytes] | None = None) -> list[str]:
    """The inherited copy's rules the schema can't express (app contract, "The inherited copy")."""
    problems = []
    paths = [f["path"] for f in stamp["files"]]
    if paths != sorted(paths, key=lambda p: p.encode("utf-8")):
        problems.append("files isn't sorted by path")
    if len({p.lower() for p in paths}) != len(paths):
        problems.append("two paths differ only in letter case")
    for path in paths:
        if path not in ("profile.md", "pins.json") and not path.startswith(INHERITED_KINDS):
            problems.append(f"{path} isn't a kind an app inherits")
    unstamped = {k: v for k, v in stamp.items() if k != "integrity"}
    if sha256(canonical(unstamped)) != stamp["integrity"]["sha256"]:
        problems.append("the integrity hash doesn't match the stamp")
    if contents is not None:
        for f in stamp["files"]:
            if f["path"] not in contents:
                problems.append(f"{f['path']} is in files but not in the copy")
            elif sha256(contents[f["path"]]) != f["sha256"]:
                problems.append(f"{f['path']} doesn't match its hash")
        for path in sorted(contents.keys() - set(paths)):
            problems.append(f"{path} is in the copy but not in files")
    return problems


def example_copy(stamp: dict) -> dict[str, bytes]:
    """The illustrative copy the example stamp describes (README, "Worked examples")."""
    return {f["path"]: b"{}\n" if f["path"].endswith(".json") else f"# {f['path']}\n".encode() for f in stamp["files"]}


class TheSchemas(unittest.TestCase):
    def test_each_schema_is_json_with_its_id(self):
        for path, kind in [
            (REPOSITORY / "repository.schema.json", "repository/1"),
            (REPOSITORY / "history.schema.json", "repository-history/1"),
            (APP / "app.schema.json", "app/1"),
            (APP / "inherited.schema.json", "inherited/1"),
            (SUITE / "suite.schema.json", "suite/1"),
        ]:
            self.assertEqual(load(path)["$id"], f"urn:quorfee:contract:{kind}", path.name)

    def test_the_declaration_requires_every_operation(self):
        required = [
            c["contains"]["const"]
            for c in load(REPOSITORY / "repository.schema.json")["properties"]["operations"]["allOf"]
        ]
        self.assertEqual(required, OPERATIONS)

    def test_every_operation_has_an_input_and_a_result(self):
        defs = load(REPOSITORY / "repository.schema.json")["$defs"]
        self.assertEqual(sorted(defs["inputs"]["properties"]), sorted(OPERATIONS + OPTIONAL))
        self.assertEqual(sorted(defs["results"]["properties"]), sorted(OPERATIONS + OPTIONAL))

    def test_the_capability_names_no_technology(self):
        """The core binds to the capability, never to a version control system or hosting service (M2-07.R1)."""
        for path in sorted(REPOSITORY.rglob("*")):
            if path.is_file() and path.parent.name != "files":
                for n, line in enumerate(path.read_text(encoding="utf-8").split("\n"), 1):
                    self.assertIsNone(TECHNOLOGY.search(line), f"{path.relative_to(ROOT)}:{n} names a technology")


class TheHistoryExample(unittest.TestCase):
    def test_it_meets_the_rules(self):
        self.assertEqual(history_problems(load(HISTORY / "history.json"), stored_files()), [])

    def test_the_rules_catch_a_missing_and_an_extra_file(self):
        stored = stored_files()
        missing = sorted(stored)[0]
        del stored[missing]
        stored["0" * 64] = b"stray\n"
        problems = history_problems(load(HISTORY / "history.json"), stored)
        self.assertIn(f"files/{missing} is missing", problems)
        self.assertIn(f"files/{'0' * 64} isn't named by any change or proposal", problems)

    def test_the_rules_catch_a_change_before_its_parent(self):
        doc = load(HISTORY / "history.json")
        doc["changes"].reverse()
        problems = history_problems(doc, stored_files())
        self.assertIn("change c1 has no parent", problems)
        self.assertIn("change c2 comes before its parent c1", problems)

    def test_the_rules_catch_an_acceptance_without_its_proposal(self):
        doc = load(HISTORY / "history.json")
        doc["proposals"][0]["state"] = "open"
        self.assertIn("change c2 names p1, which isn't an accepted proposal", history_problems(doc, stored_files()))


class TheStampExample(unittest.TestCase):
    def setUp(self):
        self.stamp = load(APP / "examples" / "inherited.json")

    def test_it_meets_the_rules(self):
        self.assertEqual(stamp_problems(self.stamp, example_copy(self.stamp)), [])

    def test_the_rules_catch_an_unsorted_list_and_a_changed_version(self):
        bad = copy.deepcopy(self.stamp)
        bad["files"].reverse()
        self.assertIn("files isn't sorted by path", stamp_problems(bad))
        bad = copy.deepcopy(self.stamp)
        bad["suite-version"] = "0.3.0"
        self.assertIn("the integrity hash doesn't match the stamp", stamp_problems(bad))

    def test_the_rules_catch_an_edited_copy_and_a_stray_file(self):
        contents = example_copy(self.stamp)
        contents["profile.md"] += b"An edit by hand.\n"
        contents["rules/extra.md"] = b"# rules/extra.md\n"
        problems = stamp_problems(self.stamp, contents)
        self.assertIn("profile.md doesn't match its hash", problems)
        self.assertIn("rules/extra.md is in the copy but not in files", problems)

    def test_the_app_example_is_on_the_stamped_version(self):
        app = front_matter(APP / "examples" / "app.md")
        self.assertEqual((app["suite"], app["suite-version"]), (self.stamp["suite"], self.stamp["suite-version"]))


def _jsonschema():
    try:
        import jsonschema
        import referencing
    except ImportError:
        if os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1":
            raise
        return None
    return jsonschema, referencing


@unittest.skipUnless(_jsonschema() or os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1", "jsonschema isn't installed")
class AgainstTheSchemas(unittest.TestCase):
    def setUp(self):
        jsonschema, referencing = _jsonschema()
        self.jsonschema = jsonschema
        self.schemas = {
            name: load(path)
            for name, path in {
                "repository": REPOSITORY / "repository.schema.json",
                "history": REPOSITORY / "history.schema.json",
                "app": APP / "app.schema.json",
                "inherited": APP / "inherited.schema.json",
                "suite": SUITE / "suite.schema.json",
            }.items()
        }
        for schema in self.schemas.values():
            jsonschema.Draft202012Validator.check_schema(schema)
        self.registry = referencing.Registry().with_resources(
            (s["$id"], referencing.Resource.from_contents(s)) for s in self.schemas.values()
        )

    def validator(self, name: str, pointer: str | None = None):
        schema = self.schemas[name]
        if pointer:
            schema = {"$ref": f"{schema['$id']}#{pointer}"}
        return self.jsonschema.Draft202012Validator(schema, registry=self.registry)

    def test_the_declarations_validate(self):
        for path in sorted((REPOSITORY / "examples").glob("declaration-*.json")):
            self.validator("repository").validate(load(path))

    def test_a_declaration_missing_an_operation_or_a_limit_is_refused(self):
        declaration = load(REPOSITORY / "examples" / "declaration-local.json")
        bad = copy.deepcopy(declaration)
        bad["operations"].remove("export")
        self.assertFalse(self.validator("repository").is_valid(bad))
        bad = copy.deepcopy(declaration)
        del bad["limits"]["history-alterable"]
        self.assertFalse(self.validator("repository").is_valid(bad))

    def test_a_later_optional_operation_can_be_declared(self):
        declaration = load(REPOSITORY / "examples" / "declaration-local.json")
        declaration["operations"].append("a-later-operation")
        self.validator("repository").validate(declaration)

    def test_every_call_validates(self):
        for call in load(REPOSITORY / "examples" / "calls.json"):
            op = call["operation"]
            self.validator("repository", f"/$defs/inputs/properties/{op}").validate(call["input"])
            if call["response"]["status"] == "done":
                self.validator("repository", f"/$defs/results/properties/{op}").validate(call["response"]["result"])

    def test_bad_inputs_are_refused(self):
        read = self.validator("repository", "/$defs/inputs/properties/read")
        for path in ["/suite.md", "rules/../suite.md", "rules//x.md", "rules/", "./suite.md"]:
            self.assertFalse(read.is_valid({"paths": [path]}), path)
        record = self.validator("repository", "/$defs/inputs/properties/record")
        person = {"kind": "person", "name": "Sam Example"}
        self.assertFalse(
            record.is_valid({"by": person, "why": "x", "files": [{"path": "a.md", "action": "remove", "content": "x"}]})
        )
        self.assertFalse(
            record.is_valid(
                {
                    "by": {"kind": "ai-role", "role": "architect"},
                    "why": "x",
                    "files": [{"path": "a.md", "action": "remove"}],
                }
            )
        )
        self.assertFalse(record.is_valid({"by": person, "why": "x", "files": []}))

    def test_bad_purge_inputs_and_results_are_refused(self):
        """The optional purge operation (M2-09.T1, ADR 0013)."""
        purge = self.validator("repository", "/$defs/inputs/properties/purge")
        good = {
            "texts": ["x y"],
            "by": {"kind": "person", "name": "Sam Example"},
            "gate": "approve-suite-change",
            "change": "0004",
        }
        purge.validate(good)
        self.assertFalse(purge.is_valid({**good, "texts": []}), "nothing to purge")
        self.assertFalse(purge.is_valid({**good, "texts": [" "]}), "only space")
        self.assertFalse(purge.is_valid({k: v for k, v in good.items() if k != "change"}), "no Change")
        self.assertFalse(purge.is_valid({k: v for k, v in good.items() if k != "gate"}), "no gate")
        result = self.validator("repository", "/$defs/results/properties/purge")
        found = {"files": [], "changes": 0, "proposals": 0, "paths": 0}
        result.validate({"point": "c9", "found": found, "unreached": []})
        self.assertFalse(result.is_valid({"point": "c9", "found": found}), "unreached left out")
        self.assertFalse(
            result.is_valid({"point": "c9", "found": found, "unreached": [{"place": "Copies", "options": []}]}),
            "a place with nothing to do",
        )

    def test_the_history_example_validates(self):
        self.validator("history").validate(load(HISTORY / "history.json"))

    def test_a_withdrawn_proposal_needs_its_withdrawal(self):
        doc = load(HISTORY / "history.json")
        del doc["proposals"][1]["withdrawn"]
        self.assertFalse(self.validator("history").is_valid(doc))

    def test_the_app_examples_validate(self):
        self.validator("app").validate(front_matter(APP / "examples" / "app.md"))
        self.validator("inherited").validate(load(APP / "examples" / "inherited.json"))

    def test_the_stamp_refuses_a_file_an_app_doesnt_inherit(self):
        stamp = load(APP / "examples" / "inherited.json")
        for path in ["changes/0001-x.md", "decisions/log.jsonl", "apps/other/app.md", "rules/../changes/x.md", "rules"]:
            bad = copy.deepcopy(stamp)
            bad["files"][0]["path"] = path
            self.assertFalse(self.validator("inherited").is_valid(bad), path)

    def test_the_suite_may_list_its_standalone_apps(self):
        suite = front_matter(SUITE / "examples" / "suite.md")
        self.validator("suite").validate(suite)
        suite["apps"] = [{"id": "first-app", "location": "../first-app"}]
        self.validator("suite").validate(suite)
        suite["apps"] = [{"id": "first-app"}]
        self.assertFalse(self.validator("suite").is_valid(suite))


if __name__ == "__main__":
    unittest.main()
