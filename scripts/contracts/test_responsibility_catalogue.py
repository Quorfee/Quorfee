# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Tests for Quorfee's default responsibility catalogue, contracts/responsibilities/*.md (M3-01.T2).

Checks that every entry meets the responsibility contract (its schema, when `jsonschema` is installed, and the
rules the schema can't express that one catalogue can be checked against on its own), that it covers every
responsibility id the backlog uses, and that it keeps apart the pairs the backlog names.

Run: python -m unittest scripts/contracts/test_responsibility_catalogue.py
"""

from __future__ import annotations

import json
import os
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CATALOGUE = ROOT / "contracts" / "responsibilities"
SCHEMA = CATALOGUE / "responsibility.schema.json"

# Every responsibility id the backlog used on 15 December 2026: in the Feature specs, ISSUES.md, the decision and
# change records, and the "Responsibility" field of every Task issue (M3-01.R1). The specs are also scanned below,
# so an id added to one later is caught.
BACKLOG_IDS = {
    "accept-app", "approve-app-change", "approve-app-design", "approve-data-processing", "approve-release",
    "approve-security", "approve-suite-change", "assess-privacy", "author-change", "build-app", "build-data-access",
    "build-database", "build-reports", "capture-feedback", "capture-requirements", "check-compliance-goals",
    "compare-with-release", "define-measures", "deploy-app", "derive-tests", "design-user-experience",
    "guard-contracts", "keep-change-record", "keep-requirements-technology-free", "maintain-pipeline",
    "manage-incidents", "manage-vulnerabilities", "model-processes", "operate-database", "own-app-goals", "plan-work",
    "recommend-adapters", "report-progress", "review-security", "support-users", "verify-app",
}  # fmt: skip

BUILDING = {"build-app", "build-database", "build-data-access", "build-reports"}
TESTING = {"derive-tests", "verify-app", "compare-with-release"}
SECURITY = {"review-security", "approve-security"}


def front_matter(path: Path) -> dict:
    lines = path.read_text(encoding="utf-8").split("\n")
    assert lines[0] == "---", f"{path.name}: no front matter"
    fields = {}
    for line in lines[1 : lines.index("---", 1)]:
        key, value = line.split(": ", 1)
        fields[key] = json.loads(value) if value[:1] in '"[' else value
    return fields


def catalogue() -> dict[str, dict]:
    return {p.stem: front_matter(p) for p in sorted(CATALOGUE.glob("*.md")) if p.name != "README.md"}


class TheCatalogue(unittest.TestCase):
    def setUp(self):
        self.entries = catalogue()

    def test_each_file_is_named_after_its_id_and_has_the_format(self):
        for name, doc in self.entries.items():
            self.assertEqual(doc["id"], name)
            self.assertEqual(doc["format"], "responsibility/1")

    def test_each_has_a_description_for_people(self):
        for name in self.entries:
            body = (CATALOGUE / f"{name}.md").read_text(encoding="utf-8").split("\n---\n", 1)[1]
            self.assertTrue(body.strip(), name)

    def test_covers_every_responsibility_id_the_backlog_uses(self):
        self.assertEqual(sorted(BACKLOG_IDS - set(self.entries)), [])

    def test_holds_nothing_the_backlog_does_not_use(self):
        self.assertEqual(sorted(set(self.entries) - BACKLOG_IDS), [])

    def test_covers_every_responsibility_a_spec_names_for_a_test(self):
        named = set()
        for spec in (ROOT / "backlog" / "features").glob("*.md"):
            named |= set(re.findall(r"by [a-z-]+ \(([a-z][a-z0-9-]*)\)", spec.read_text(encoding="utf-8")))
        self.assertTrue(named)
        self.assertEqual(sorted(named - set(self.entries)), [])

    def test_every_pair_names_a_catalogued_id_other_than_itself_and_is_listed_on_both_sides(self):
        for rid, doc in self.entries.items():
            for other in doc.get("incompatible-with", []):
                self.assertNotEqual(other, rid)
                self.assertIn(other, self.entries, f"{rid} names unknown {other}")
                self.assertIn(rid, self.entries[other].get("incompatible-with", []), f"{other} doesn't list {rid}")

    def test_lists_are_sorted(self):
        for rid, doc in self.entries.items():
            pairs = doc.get("incompatible-with", [])
            self.assertEqual(pairs, sorted(pairs), rid)


class ThePairs(unittest.TestCase):
    """The pairs the backlog names (ISSUES.md, M5-06, M5-10) and the owner's choice for security (Change 0006)."""

    def setUp(self):
        self.pairs = {rid: set(doc.get("incompatible-with", [])) for rid, doc in catalogue().items()}

    def test_building_is_kept_apart_from_testing(self):
        for build in BUILDING:
            self.assertLessEqual(TESTING, self.pairs[build], build)

    def test_building_is_kept_apart_from_reviewing_and_approving_security(self):
        for build in BUILDING:
            self.assertLessEqual(SECURITY, self.pairs[build], build)

    def test_accepting_the_app_is_kept_apart_from_building_it(self):
        self.assertLessEqual({"build-app", "build-database", "build-data-access"}, self.pairs["accept-app"])

    def test_deploying_is_kept_apart_from_approving_the_release(self):
        self.assertIn("approve-release", self.pairs["deploy-app"])

    def test_there_is_no_implement_security_responsibility(self):
        self.assertNotIn("implement-security", self.pairs)

    def test_authoring_a_change_has_no_pair(self):
        self.assertEqual(self.pairs["author-change"], set())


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
    def test_every_entry_validates(self):
        validator = _validator().Draft202012Validator(json.loads(SCHEMA.read_text(encoding="utf-8")))
        for name, doc in catalogue().items():
            errors = [e.message for e in validator.iter_errors(doc)]
            self.assertEqual(errors, [], name)


if __name__ == "__main__":
    unittest.main()
