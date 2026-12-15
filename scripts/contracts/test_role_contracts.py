# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Tests for the role manifest and responsibility contracts, contracts/role/ and contracts/responsibilities/
(M3-01.T1).

Checks that each schema is a well-formed JSON Schema document, that the worked examples meet the schemas and
the rules the schemas can't express, and that those rules, as written here, catch what they are meant to catch.
If the `jsonschema` package is installed, the examples are also validated against the schemas, and the schemas
are shown to refuse bad documents. Without it those tests are skipped, except where QUORFEE_REQUIRE_JSONSCHEMA=1,
as in CI, which installs a pinned jsonschema so they always run there.

The cross-file checks here are a test of the contracts' examples, not Quorfee's implementation of the rules,
which is `quorfee check` (M3-01.T3).

Run: python -m unittest scripts/contracts/test_role_contracts.py
"""

from __future__ import annotations

import copy
import json
import os
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ROLE = ROOT / "contracts" / "role"
RESPONSIBILITY = ROOT / "contracts" / "responsibilities"
ID = re.compile(r"^[a-z](?:[a-z0-9]|-(?=[a-z0-9]))*$")


def load(path: Path):
    return json.loads(path.read_text(encoding="utf-8"))


def front_matter(path: Path) -> dict:
    """The front matter of an example: `key: value` lines, each value plain, double-quoted or a bracketed list of
    double-quoted strings, the forms the examples use."""
    lines = path.read_text(encoding="utf-8").split("\n")
    assert lines[0] == "---", f"{path.name}: no front matter"
    fields = {}
    for line in lines[1 : lines.index("---", 1)]:
        key, value = line.split(": ", 1)
        fields[key] = json.loads(value) if value[:1] in '"[' else value
    return fields


def examples(folder: Path) -> dict[str, dict]:
    return {p.stem: front_matter(p) for p in sorted((folder / "examples").glob("*.md"))}


def rule_problems(responsibilities: dict[str, dict], roles: dict[str, dict], choices=frozenset()) -> list[str]:
    """The rules the schemas can't express, for one set of responsibilities and roles. `choices` holds the
    incompatible pairs the profile records as informed choices, each as a frozenset of two ids."""
    problems = []
    for name, doc in {**responsibilities, **roles}.items():
        if doc["id"] != name:
            problems.append(f"{name}.md holds id {doc['id']}")
    for rid, doc in responsibilities.items():
        for other in doc.get("incompatible-with", []):
            if other == rid:
                problems.append(f"{rid} is incompatible with itself")
            elif other not in responsibilities:
                problems.append(f"{rid} names unknown {other}")
            elif rid not in responsibilities[other].get("incompatible-with", []):
                problems.append(f"{rid} lists {other}, which doesn't list it back")
    held = set()
    for role_id, role in roles.items():
        if role.get("retired"):
            continue
        for rid in role["responsibilities"]:
            if rid not in responsibilities:
                problems.append(f"{role_id} holds unknown {rid}")
                continue
            if responsibilities[rid].get("retired"):
                problems.append(f"{role_id} holds retired {rid}")
                continue
            held.add(rid)
            for other in responsibilities[rid].get("incompatible-with", []):
                pair = frozenset((rid, other))
                if other in role["responsibilities"] and rid < other and pair not in choices:
                    problems.append(f"{role_id} holds the incompatible pair {rid} and {other}")
    for rid in sorted(set(responsibilities) - held):
        if not responsibilities[rid].get("retired"):
            problems.append(f"{rid} is held by no role")
    return problems


class TheSchemas(unittest.TestCase):
    def test_are_draft_2020_12_with_their_ids_and_formats(self):
        for path, kind in (
            (ROLE / "role.schema.json", "role/1"),
            (RESPONSIBILITY / "responsibility.schema.json", "responsibility/1"),
        ):
            schema = load(path)
            self.assertEqual(schema["$schema"], "https://json-schema.org/draft/2020-12/schema")
            self.assertEqual(schema["$id"], f"urn:quorfee:contract:{kind}")
            self.assertEqual(schema["properties"]["format"]["const"], kind)

    def test_ids_follow_adr_0004(self):
        for path in (ROLE / "role.schema.json", RESPONSIBILITY / "responsibility.schema.json"):
            id_rule = load(path)["$defs"]["id"]
            self.assertEqual(id_rule["pattern"], ID.pattern)
            self.assertEqual(id_rule["maxLength"], 64)

    def test_role_groups_are_the_three(self):
        self.assertEqual(
            load(ROLE / "role.schema.json")["properties"]["group"]["enum"], ["managerial", "supportive", "operational"]
        )

    def test_every_pattern_compiles(self):
        for path in (ROLE / "role.schema.json", RESPONSIBILITY / "responsibility.schema.json"):
            text = path.read_text(encoding="utf-8")
            for pattern in re.findall(r'"pattern":\s*("(?:[^"\\]|\\.)*")', text):
                re.compile(json.loads(pattern))


class TheExamples(unittest.TestCase):
    def setUp(self):
        self.responsibilities = examples(RESPONSIBILITY)
        self.roles = examples(ROLE)

    def test_there_are_examples_of_both(self):
        self.assertGreaterEqual(len(self.responsibilities), 2)
        self.assertGreaterEqual(len(self.roles), 2)

    def test_include_an_incompatible_pair(self):
        self.assertTrue(any(doc.get("incompatible-with") for doc in self.responsibilities.values()))

    def test_meet_every_rule(self):
        self.assertEqual(rule_problems(self.responsibilities, self.roles), [])

    def test_never_use_a_sample_domain_term(self):
        terms = {"golf", "golfer", "nickname"}
        for folder in (ROLE, RESPONSIBILITY):
            for path in (folder / "examples").glob("*.md"):
                text = path.read_text(encoding="utf-8").lower()
                self.assertFalse([t for t in terms if t in text], path.name)


class TheRules(unittest.TestCase):
    """The rules catch what they should, on changed copies of the examples (M3-01.R2's cases)."""

    def setUp(self):
        self.responsibilities = examples(RESPONSIBILITY)
        self.roles = examples(ROLE)

    def merged(self):
        roles = copy.deepcopy(self.roles)
        writer = roles.pop("example-reviewer")
        roles["example-writer"]["responsibilities"] += writer["responsibilities"]
        return roles

    def test_merging_an_incompatible_pair_into_one_role_is_refused(self):
        problems = rule_problems(self.responsibilities, self.merged())
        self.assertEqual(
            problems, ["example-writer holds the incompatible pair draft-example-document and review-example-document"]
        )

    def test_the_same_merge_with_a_recorded_informed_choice_is_accepted(self):
        choice = frozenset({"draft-example-document", "review-example-document"})
        self.assertEqual(rule_problems(self.responsibilities, self.merged(), {choice}), [])

    def test_removing_the_only_role_holding_a_responsibility_is_refused(self):
        roles = copy.deepcopy(self.roles)
        del roles["example-reviewer"]
        self.assertEqual(rule_problems(self.responsibilities, roles), ["review-example-document is held by no role"])

    def test_a_pair_listed_on_one_side_only_is_refused(self):
        responsibilities = copy.deepcopy(self.responsibilities)
        responsibilities["review-example-document"]["incompatible-with"] = []
        self.assertIn(
            "draft-example-document lists review-example-document, which doesn't list it back",
            rule_problems(responsibilities, self.roles),
        )

    def test_an_unknown_responsibility_is_refused(self):
        roles = copy.deepcopy(self.roles)
        roles["example-reviewer"]["responsibilities"].append("approve-example-budget")
        self.assertIn(
            "example-reviewer holds unknown approve-example-budget", rule_problems(self.responsibilities, roles)
        )

    def test_a_file_not_named_after_its_id_is_refused(self):
        roles = copy.deepcopy(self.roles)
        roles["example-reviewer"]["id"] = "example-checker"
        self.assertIn("example-reviewer.md holds id example-checker", rule_problems(self.responsibilities, roles))

    def test_renaming_a_role_changes_only_its_name(self):
        roles = copy.deepcopy(self.roles)
        roles["example-reviewer"]["name"] = "Example Checker"
        self.assertEqual(rule_problems(self.responsibilities, roles), [])

    def test_retiring_the_only_role_holding_a_responsibility_is_refused(self):
        roles = copy.deepcopy(self.roles)
        roles["example-reviewer"]["retired"] = True
        self.assertEqual(rule_problems(self.responsibilities, roles), ["review-example-document is held by no role"])

    def test_splitting_a_role_retires_the_old_one(self):
        roles = copy.deepcopy(self.roles)
        roles["example-writer"]["retired"] = True
        roles["example-drafter"] = {**roles["example-writer"], "id": "example-drafter", "retired": False}
        roles["example-drafter"]["responsibilities"] = ["draft-example-document"]
        roles["example-publisher"] = {**roles["example-drafter"], "id": "example-publisher"}
        roles["example-publisher"]["responsibilities"] = ["publish-example-document"]
        self.assertEqual(rule_problems(self.responsibilities, roles), [])

    def test_a_retired_responsibility_is_held_by_no_role_in_use(self):
        responsibilities = copy.deepcopy(self.responsibilities)
        responsibilities["publish-example-document"]["retired"] = True
        self.assertEqual(
            rule_problems(responsibilities, self.roles), ["example-writer holds retired publish-example-document"]
        )
        roles = copy.deepcopy(self.roles)
        roles["example-writer"]["responsibilities"] = ["draft-example-document"]
        self.assertEqual(rule_problems(responsibilities, roles), [])


def _validator():
    try:
        import jsonschema
    except ImportError:
        if os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1":
            raise
        return None
    return jsonschema


@unittest.skipUnless(_validator() or os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1", "jsonschema isn't installed")
class AgainstTheSchemas(unittest.TestCase):
    def setUp(self):
        jsonschema = _validator()
        self.role = jsonschema.Draft202012Validator(load(ROLE / "role.schema.json"))
        self.responsibility = jsonschema.Draft202012Validator(load(RESPONSIBILITY / "responsibility.schema.json"))
        jsonschema.Draft202012Validator.check_schema(self.role.schema)
        jsonschema.Draft202012Validator.check_schema(self.responsibility.schema)

    def test_the_examples_validate(self):
        for doc in examples(ROLE).values():
            self.role.validate(doc)
        for doc in examples(RESPONSIBILITY).values():
            self.responsibility.validate(doc)

    def test_bad_roles_are_refused(self):
        good = examples(ROLE)["example-writer"]
        for change in (
            lambda d: d.__setitem__("format", "role/2"),
            lambda d: d.__setitem__("id", "Example_Writer"),
            lambda d: d.__setitem__("id", "a" * 65),
            lambda d: d.__setitem__("name", ""),
            lambda d: d.__setitem__("name", "two\nlines"),
            lambda d: d.__setitem__("group", "technical"),
            lambda d: d.__setitem__("responsibilities", []),
            lambda d: d.__setitem__("responsibilities", ["draft-example-document", "draft-example-document"]),
            lambda d: d.__setitem__("skills", ["Not An Id"]),
            lambda d: d.__setitem__("retired", "yes"),
            lambda d: d.pop("group"),
            lambda d: d.pop("responsibilities"),
        ):
            doc = copy.deepcopy(good)
            change(doc)
            self.assertFalse(self.role.is_valid(doc), doc)

    def test_bad_responsibilities_are_refused(self):
        good = examples(RESPONSIBILITY)["draft-example-document"]
        for change in (
            lambda d: d.__setitem__("format", "responsibility/2"),
            lambda d: d.__setitem__("id", "-draft"),
            lambda d: d.__setitem__("incompatible-with", "review-example-document"),
            lambda d: d.__setitem__("incompatible-with", ["review-example-document"] * 2),
            lambda d: d.__setitem__("retired", "true"),
            lambda d: d.pop("name"),
        ):
            doc = copy.deepcopy(good)
            change(doc)
            self.assertFalse(self.responsibility.is_valid(doc), doc)

    def test_optional_fields_can_be_left_out_and_unknown_ones_are_ignored(self):
        role = examples(ROLE)["example-reviewer"]
        self.assertNotIn("skills", role)
        self.role.validate({**role, "later-field": "ignored"})
        self.responsibility.validate({**examples(RESPONSIBILITY)["publish-example-document"], "later-field": 1})

    def test_retired_is_true_or_false(self):
        for retired in (True, False):
            self.role.validate({**examples(ROLE)["example-reviewer"], "retired": retired})
            self.responsibility.validate({**examples(RESPONSIBILITY)["publish-example-document"], "retired": retired})


if __name__ == "__main__":
    unittest.main()
