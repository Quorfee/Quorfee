# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Tests for the provisional profile contract, contracts/profile/ (M2-01.T2).

Checks that the schema is a well-formed JSON Schema document and that the worked example meets it and the rules
the schema can't express. If the `jsonschema` package is installed, the example is validated against the schema,
and the schema is shown to refuse bad profiles. Without it those tests are skipped, except where
QUORFEE_REQUIRE_JSONSCHEMA=1, as in CI.

The example's front matter is read by `front_matter` below, which reads only the forms a profile written by the
setup interview uses: plain or double-quoted scalars, bracketed lists of double-quoted strings, a map of scalars,
and a list of maps. It is a test helper, not Quorfee's reader, which is `quorfee check` (M2).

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
ID = re.compile(r"^[a-z](?:[a-z0-9]|-(?=[a-z0-9]))*$")


def load(path: Path):
    return json.loads(path.read_text(encoding="utf-8"))


def scalar(text: str):
    return json.loads(text) if text[:1] in '"[' else text


def front_matter(path: Path) -> dict:
    lines = path.read_text(encoding="utf-8").split("\n")
    assert lines[0] == "---", f"{path.name}: no front matter"
    block = lines[1 : lines.index("---", 1)]
    fields: dict = {}
    key = None
    for line in block:
        if not line.startswith(" "):
            key, _, value = line.partition(":")
            fields[key] = scalar(value.strip()) if value.strip() else None
        elif line.startswith("  - "):
            name, _, value = line[4:].partition(": ")
            fields[key] = (fields[key] or []) + [{name: scalar(value)}]
        elif line.startswith("    "):
            name, _, value = line.strip().partition(": ")
            fields[key][-1][name] = scalar(value)
        else:
            name, _, value = line.strip().partition(": ")
            fields[key] = {**(fields[key] or {}), name: scalar(value)}
    return fields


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


if __name__ == "__main__":
    unittest.main()
