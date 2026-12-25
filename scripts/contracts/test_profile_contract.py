# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Tests for the profile contract, contracts/profile/: profile/1 (M2-01.T2), and profile/2, the owner-type catalogue
and migrations (M2-02.T1).

Checks that each schema is a well-formed JSON Schema document and that the worked examples meet them and the rules
the schemas can't express. M2-02.V1's contract half: the profile/1 example migrates to profile/2, by the migration
as data, and validates. M2-02.V3: a test-only owner type added by a new version of the catalogue is accepted with no
change to the profile's schema or to the default flow's reader. If the `jsonschema` package is installed, the example is validated against the schema,
and the schema is shown to refuse bad profiles. Without it those tests are skipped, except where
QUORFEE_REQUIRE_JSONSCHEMA=1, as in CI.

The example's front matter is read by `front_matter` below, which reads only the forms a profile written by the
setup interview uses: plain or double-quoted scalars, true and false, bracketed lists of double-quoted strings, maps,
lists of maps, and maps of lists of maps. It is a test helper, not Quorfee's reader, which is `quorfee check` (M2).

Run: python -m unittest scripts/contracts/test_profile_contract.py
"""

from __future__ import annotations

import copy
import json
import os
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PROFILE = ROOT / "contracts" / "profile"
SCHEMA = PROFILE / "profile.schema.json"
EXAMPLE = PROFILE / "examples" / "profile.md"
SCHEMA_2 = PROFILE / "v2" / "profile.schema.json"
EXAMPLES_2 = sorted((PROFILE / "examples" / "v2").glob("*.md"))
OWNER_TYPES = PROFILE / "owner-types.json"
OWNER_TYPES_SCHEMA = PROFILE / "owner-types.schema.json"
MIGRATION_SCHEMA = PROFILE / "migrations" / "migration.schema.json"
MIGRATIONS = sorted((PROFILE / "migrations").glob("profile-*-to-*.json"))
SETUP_FLOW = ROOT / "contracts" / "interview" / "setup.json"
RESPONSIBILITIES = ROOT / "contracts" / "responsibilities"
ROLES = ROOT / "roles"
ID = re.compile(r"^[a-z](?:[a-z0-9]|-(?=[a-z0-9]))*$")


def load(path: Path):
    return json.loads(path.read_text(encoding="utf-8"))


def scalar(text: str):
    return json.loads(text) if text[:1] in '"[' or text in ("true", "false") else text


def front_matter(path: Path) -> dict:
    lines = path.read_text(encoding="utf-8").split("\n")
    assert lines[0] == "---", f"{path.name}: no front matter"
    return _block([line for line in lines[1 : lines.index("---", 1)] if line.strip()], 0)


def _block(lines: list[str], indent: int):
    """A map, or a list of maps, at this indent: the nested forms a profile uses, within ADR 0004's safe subset."""
    pad = " " * indent
    if lines and lines[0].startswith(pad + "- "):
        items: list = []
        for i, line in enumerate(lines):
            if line.startswith(pad + "- "):
                rest = [pad + "  " + line[indent + 2 :]] + [
                    m
                    for m in _until(lines[i + 1 :], lambda m: m.startswith(pad + "- ") or not m.startswith(pad + "  "))
                ]
                items.append(_block(rest, indent + 2))
        return items
    fields: dict = {}
    for i, line in enumerate(lines):
        if not line.startswith(pad) or line[indent] == " ":
            continue
        key, _, value = line[indent:].partition(":")
        value = value.strip()
        if value:
            fields[key] = scalar(value)
        else:
            fields[key] = _block(list(_until(lines[i + 1 :], lambda m: not m.startswith(pad + " "))), indent + 2)
    return fields


def _until(lines: list[str], stop):
    for line in lines:
        if stop(line):
            return
        yield line


def rule_problems(profile: dict) -> list[str]:
    """The contract's rules 1 and 2: technology only under adapters, and each question's answer in one place."""
    problems = []
    answered = set(profile.get("answers", {}))
    later = set(profile.get("ask-later", []))
    for qid in sorted(answered & later):
        problems.append(f"{qid} is both answered and left to ask later")
    for value in [v for v in profile.get("answers", {}).values() if isinstance(v, list)]:
        if any("/" in item for item in value):
            problems.append(f"an answer names an adapter: {value}")
    for planned in profile.get("planned", []):
        if planned["option"] in profile.get("answers", {}).get(planned["question"], []):
            problems.append(f"{planned['option']} is both started with and planned")
    return problems


class TheSchema(unittest.TestCase):
    def test_is_draft_2020_12_with_its_id_and_format(self):
        schema = load(SCHEMA)
        self.assertEqual(schema["$schema"], "https://json-schema.org/draft/2020-12/schema")
        self.assertEqual(schema["$id"], "urn:quorfee:contract:profile/1")
        self.assertEqual(schema["properties"]["format"]["const"], "profile/1")
        self.assertEqual(schema["$defs"]["id"]["pattern"], ID.pattern)

    def test_every_pattern_compiles(self):
        for pattern in re.findall(r'"pattern":\s*("(?:[^"\\]|\\.)*")', SCHEMA.read_text(encoding="utf-8")):
            re.compile(json.loads(pattern))


class TheExample(unittest.TestCase):
    def test_meets_the_rules(self):
        profile = front_matter(EXAMPLE)
        self.assertEqual(profile["format"], "profile/1")
        self.assertEqual(rule_problems(profile), [])

    def test_the_rules_catch_what_they_should(self):
        profile = front_matter(EXAMPLE)
        bad = copy.deepcopy(profile)
        bad["ask-later"].append("look-and-feel")
        self.assertIn("look-and-feel is both answered and left to ask later", rule_problems(bad))
        bad = copy.deepcopy(profile)
        bad["answers"]["change-method"] = ["example/some-adapter"]
        self.assertTrue(any("names an adapter" in p for p in rule_problems(bad)))
        bad = copy.deepcopy(profile)
        bad["planned"].append({"question": "form-factors", "option": "web"})
        self.assertIn("web is both started with and planned", rule_problems(bad))


def migrate(profile: dict, migration: dict, supplied: dict) -> dict:
    """Applies a migration's steps in order, as the contract's rule 10 says. A reference reading, not the core's."""
    assert profile["format"] == migration["from"], f"a {profile['format']} profile can't take {migration['from']}"
    out = copy.deepcopy(profile)
    for step in migration["steps"]:
        if "set" in step:
            out[step["set"]] = copy.deepcopy(step["value"])
        elif "rename" in step and step["rename"] in out:
            out[step["to"]] = out.pop(step["rename"])
        elif "remove" in step:
            out.pop(step["remove"], None)
        elif "supply" in step and step["supply"] not in out and ("when" not in step or step["when"] in out):
            out[step["supply"]] = supplied[step["supply"]]
    return out


def catalogue_ids(folder: Path, kind: str) -> set[str]:
    ids = set()
    for path in folder.glob("*.md"):
        text = path.read_text(encoding="utf-8")
        if f"format: {kind}/1" in text:
            ids.add(re.search(r'^id: "([^"]+)"', text, re.M).group(1))
    return ids


def gate_problems(profile: dict, responsibilities: set[str], roles: set[str]) -> list[str]:
    """Rule 8: each gate names a responsibility in the catalogue, and each AI role a role there."""
    problems = []
    for gate, holders in profile.get("gates", {}).items():
        if gate not in responsibilities:
            problems.append(f"{gate} isn't a responsibility")
        problems += [f"{h['ai-role']} isn't a role" for h in holders if "ai-role" in h and h["ai-role"] not in roles]
    changes = profile.get("profile-changes", {})
    if "gate" in changes and changes["gate"] not in responsibilities:
        problems.append(f"{changes['gate']} isn't a responsibility")
    return problems


class ProfileTwo(unittest.TestCase):
    def test_is_draft_2020_12_with_its_id_and_format(self):
        schema = load(SCHEMA_2)
        self.assertEqual(schema["$id"], "urn:quorfee:contract:profile/2")
        self.assertEqual(schema["properties"]["format"]["const"], "profile/2")
        self.assertEqual(schema["$defs"]["id"]["pattern"], ID.pattern)
        # Rule 7: the owner type isn't an enum here, so a new one needs no change to this schema.
        self.assertNotIn("enum", schema["properties"]["owner-type"])

    def test_the_examples_meet_the_rules(self):
        responsibilities = catalogue_ids(RESPONSIBILITIES, "responsibility")
        roles = catalogue_ids(ROLES, "role")
        owner_types = {t["id"] for t in load(OWNER_TYPES)["owner-types"]}
        self.assertTrue(EXAMPLES_2)
        for path in EXAMPLES_2:
            with self.subTest(example=path.name):
                profile = front_matter(path)
                self.assertEqual(profile["format"], "profile/2")
                self.assertEqual(rule_problems(profile), [])
                self.assertEqual(gate_problems(profile, responsibilities, roles), [])
                self.assertIn(profile["owner-type"], owner_types)

    def test_the_gate_rule_catches_what_it_should(self):
        profile = front_matter(PROFILE / "examples" / "v2" / "profile.md")
        profile["gates"]["no-such-gate"] = [{"ai-role": "no-such-role"}]
        problems = gate_problems(
            profile, catalogue_ids(RESPONSIBILITIES, "responsibility"), catalogue_ids(ROLES, "role")
        )
        self.assertEqual(problems, ["no-such-gate isn't a responsibility", "no-such-role isn't a role"])


class TheOwnerTypes(unittest.TestCase):
    def test_the_default_flow_offers_only_owner_types_in_the_catalogue(self):
        catalogue = load(OWNER_TYPES)
        flow = load(SETUP_FLOW)
        question = next(q for q in flow["questions"] if q["id"] == flow["owner-type"])
        offered = [o["id"] for o in question["answer"]["options"]]
        self.assertEqual(offered, [t["id"] for t in catalogue["owner-types"] if not t.get("retired")])
        for q in flow["questions"]:
            self.assertTrue(set(q.get("for", [])) <= set(offered), q["id"])

    def test_no_game_specific_type_is_shipped(self):
        self.assertNotIn("creative", {t["id"] for t in load(OWNER_TYPES)["owner-types"]})


class TheMigrations(unittest.TestCase):
    def test_one_for_each_major_version_up_to_the_latest(self):
        chain = [load(m) for m in MIGRATIONS]
        self.assertEqual([(m["from"], m["to"]) for m in chain], [("profile/1", "profile/2")])
        self.assertEqual(chain[-1]["to"], load(SCHEMA_2)["properties"]["format"]["const"])

    def test_a_profile_not_set_up_needs_nothing_supplied(self):
        bindings = {"format": "profile/1", "adapters": {"repository": "example/local-folder"}}
        self.assertEqual(
            migrate(bindings, load(MIGRATIONS[0]), {}),
            {"format": "profile/2", "adapters": {"repository": "example/local-folder"}},
        )


def _validator():
    try:
        import jsonschema
    except ImportError:
        if os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1":
            raise
        return None
    return jsonschema


@unittest.skipUnless(_validator() or os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1", "jsonschema isn't installed")
class AgainstTheSchema(unittest.TestCase):
    def setUp(self):
        jsonschema = _validator()
        jsonschema.Draft202012Validator.check_schema(load(SCHEMA))
        self.validator = jsonschema.Draft202012Validator(load(SCHEMA))

    def test_the_example_validates(self):
        self.validator.validate(front_matter(EXAMPLE))

    def test_bad_profiles_are_refused(self):
        for change in (
            lambda p: p.__setitem__("format", "profile/2"),
            lambda p: p.pop("owner-type"),
            lambda p: p.pop("interview"),
            lambda p: p["adapters"].__setitem__("storage", "no-publisher"),
            lambda p: p["adapters"].__setitem__("Not An Id", "example/x"),
            lambda p: p["answers"].__setitem__("look-and-feel", "two\nlines"),
            lambda p: p["answers"].__setitem__("form-factors", []),
            lambda p: p["planned"].append({"question": "form-factors"}),
            lambda p: p.__setitem__("ask-later", ["brand", "brand"]),
        ):
            profile = copy.deepcopy(front_matter(EXAMPLE))
            change(profile)
            with self.subTest(profile=profile):
                self.assertFalse(self.validator.is_valid(profile))


@unittest.skipUnless(_validator() or os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1", "jsonschema isn't installed")
class AgainstTheVersionTwoSchemas(unittest.TestCase):
    def setUp(self):
        jsonschema = _validator()
        self.jsonschema = jsonschema
        for path in (SCHEMA_2, OWNER_TYPES_SCHEMA, MIGRATION_SCHEMA):
            jsonschema.Draft202012Validator.check_schema(load(path))
        self.profile = jsonschema.Draft202012Validator(load(SCHEMA_2))

    def test_the_examples_catalogue_and_migrations_validate(self):
        for path in EXAMPLES_2:
            self.profile.validate(front_matter(path))
        self.jsonschema.Draft202012Validator(load(OWNER_TYPES_SCHEMA)).validate(load(OWNER_TYPES))
        for path in MIGRATIONS:
            self.jsonschema.Draft202012Validator(load(MIGRATION_SCHEMA)).validate(load(path))

    # M2-02.V1, the contract's half: a profile/1 profile migrates to profile/2 and validates. The core's migration is
    # M2-02.T2's, with the plain-English diff.
    def test_a_version_one_profile_migrates_to_version_two_and_validates(self):
        old = front_matter(EXAMPLE)
        self.assertFalse(self.profile.is_valid(old))
        new = migrate(old, load(MIGRATIONS[0]), {"owner": "Sam Example"})
        self.profile.validate(new)
        self.assertEqual(
            {k: v for k, v in new.items() if k not in ("format", "owner")},
            {k: v for k, v in old.items() if k != "format"},
        )
        self.assertEqual(rule_problems(new), [])

    def test_bad_profiles_are_refused(self):
        example = front_matter(PROFILE / "examples" / "v2" / "profile.md")
        for change in (
            lambda p: p.pop("owner"),
            lambda p: p.__setitem__("owner", "two\nlines"),
            lambda p: p.__setitem__("format", "profile/1"),
            lambda p: p["gates"].__setitem__("approve-security", []),
            lambda p: p["gates"].__setitem__("approve-security", [{"person": "Ana", "ai-role": "tester"}]),
            lambda p: p["gates"].__setitem__("approve-security", [{"team": "security"}]),
            lambda p: p["gates"].__setitem__("Not An Id", [{"person": "Ana"}]),
            lambda p: p["profile-changes"].pop("needs-approval"),
            lambda p: p["profile-changes"].__setitem__("needs-approval", "yes"),
            lambda p: p["profile-changes"].__setitem__("quorum", 2),
        ):
            profile = copy.deepcopy(example)
            change(profile)
            with self.subTest(profile=profile):
                self.assertFalse(self.profile.is_valid(profile))
        not_set_up = {"format": "profile/2", "adapters": {"repository": "example/local-folder"}, "owner": "Sam Example"}
        self.assertFalse(self.profile.is_valid(not_set_up))

    # M2-02.V3: a test-only owner type, added through a new version of the catalogue, is accepted with no change to
    # the profile's schema. The core's half is a core test (SetupInterviewTests).
    def test_an_owner_type_is_added_by_a_new_catalogue_version_alone(self):
        catalogue = load(OWNER_TYPES)
        major, minor, _ = (int(n) for n in catalogue["version"].split("."))
        catalogue["version"] = f"{major}.{minor + 1}.0"
        catalogue["owner-types"].append(
            {"id": "example-test-type", "name": "A test-only owner type", "description": "Only for this test."}
        )
        self.jsonschema.Draft202012Validator(load(OWNER_TYPES_SCHEMA)).validate(catalogue)
        profile = front_matter(PROFILE / "examples" / "v2" / "individual.md")
        profile["owner-type"] = "example-test-type"
        self.profile.validate(profile)

    def test_bad_catalogues_and_migrations_are_refused(self):
        types = self.jsonschema.Draft202012Validator(load(OWNER_TYPES_SCHEMA))
        for change in (
            lambda c: c.__setitem__("version", "1.0"),
            lambda c: c.__setitem__("owner-types", []),
            lambda c: c["owner-types"][0].__setitem__("id", "Organisation"),
            lambda c: c["owner-types"][0].pop("description"),
            lambda c: c["owner-types"][0].__setitem__("retired", False),
        ):
            catalogue = load(OWNER_TYPES)
            change(catalogue)
            with self.subTest(catalogue=catalogue):
                self.assertFalse(types.is_valid(catalogue))
        migrations = self.jsonschema.Draft202012Validator(load(MIGRATION_SCHEMA))
        for change in (
            lambda m: m.__setitem__("steps", []),
            lambda m: m["steps"].append({"set": "x"}),
            lambda m: m["steps"].append({"supply": "x"}),
            lambda m: m["steps"].append({"rename": "x", "to": "y", "remove": "z"}),
            lambda m: m.__setitem__("to", "decision/2"),
        ):
            migration = load(MIGRATIONS[0])
            change(migration)
            with self.subTest(migration=migration):
                self.assertFalse(migrations.is_valid(migration))


if __name__ == "__main__":
    unittest.main()
