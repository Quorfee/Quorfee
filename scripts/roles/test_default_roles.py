# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Tests for Quorfee's default role manifests, roles/*.md (M3-01.T4).

Checks the default roles against the role contract (contracts/role/) and the default responsibility catalogue
(contracts/responsibilities/): every role validates, holds only catalogued responsibilities and no incompatible
pair, and every catalogued responsibility is held. Also checks the set is the one M3-01 lists, in its groups, and
that each role holds the responsibilities the backlog gives it.

Run: python -m unittest scripts/roles/test_default_roles.py
"""

from __future__ import annotations

import json
import os
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ROLES = ROOT / "roles"
CATALOGUE = ROOT / "contracts" / "responsibilities"
SCHEMA = ROOT / "contracts" / "role" / "role.schema.json"

# M3-01's default set, by group, as the Feature lists it.
GROUPS = {
    "managerial": {"product-owner", "project-manager", "architect", "change-controller"},
    "supportive": {"business-analyst", "security-officer", "privacy-compliance-officer", "tester", "support-technician"},
    "operational": {
        "ux-designer", "database-developer", "orm-developer", "application-developer", "database-administrator",
        "data-analyst", "release-engineer",
    },
}  # fmt: skip

# What the backlog gives each role: the role label and "Responsibility" field of every Task issue, and the specs'
# and ISSUES.md's words. The five the backlog gives no role are in roles/README.md, "Decisions made beyond the
# requirements".
FROM_THE_BACKLOG = {
    "product-owner": {"own-app-goals", "accept-app"},
    "project-manager": {"plan-work", "report-progress"},
    "architect": {"guard-contracts", "recommend-adapters", "approve-app-design"},
    "change-controller": {"keep-change-record"},
    "business-analyst": {"capture-requirements", "keep-requirements-technology-free", "model-processes"},
    "security-officer": {"review-security", "approve-security", "manage-vulnerabilities"},
    "privacy-compliance-officer": {"assess-privacy", "approve-data-processing", "check-compliance-goals"},
    "tester": {"derive-tests", "verify-app", "compare-with-release"},
    "support-technician": {"support-users", "manage-incidents", "capture-feedback"},
    "ux-designer": {"design-user-experience"},
    "database-developer": {"build-database"},
    "application-developer": {"build-app"},
    "database-administrator": {"operate-database"},
    "data-analyst": {"define-measures", "build-reports"},
    "release-engineer": {"maintain-pipeline", "deploy-app"},
}


def front_matter(path: Path) -> dict:
    lines = path.read_text(encoding="utf-8").split("\n")
    assert lines[0] == "---", f"{path.name}: no front matter"
    fields = {}
    for line in lines[1 : lines.index("---", 1)]:
        key, value = line.split(": ", 1)
        fields[key] = json.loads(value) if value[:1] in '"[' else value
    return fields


def documents(folder: Path) -> dict[str, dict]:
    return {p.stem: front_matter(p) for p in sorted(folder.glob("*.md")) if p.name != "README.md"}


class TheDefaultRoles(unittest.TestCase):
    def setUp(self):
        self.roles = documents(ROLES)
        self.catalogue = documents(CATALOGUE)

    def test_are_the_set_m3_01_lists_in_its_groups(self):
        self.assertEqual(set(self.roles), set().union(*GROUPS.values()))
        for group, ids in GROUPS.items():
            for rid in ids:
                self.assertEqual(self.roles[rid]["group"], group, rid)

    def test_each_file_is_named_after_its_id_with_the_format_and_a_description(self):
        for name, doc in self.roles.items():
            self.assertEqual(doc["id"], name)
            self.assertEqual(doc["format"], "role/1")
            body = (ROLES / f"{name}.md").read_text(encoding="utf-8").split("\n---\n", 1)[1]
            self.assertTrue(body.strip(), name)

    def test_hold_only_catalogued_responsibilities(self):
        for rid, role in self.roles.items():
            self.assertEqual(sorted(set(role["responsibilities"]) - set(self.catalogue)), [], rid)

    def test_no_role_holds_an_incompatible_pair(self):
        for rid, role in self.roles.items():
            held = set(role["responsibilities"])
            for r in held:
                clash = held & set(self.catalogue[r].get("incompatible-with", []))
                self.assertEqual(clash, set(), f"{rid} holds {r} with {sorted(clash)}")

    def test_every_catalogued_responsibility_is_held(self):
        held = {r for role in self.roles.values() for r in role["responsibilities"]}
        self.assertEqual(sorted(set(self.catalogue) - held), [])

    def test_each_role_holds_what_the_backlog_gives_it(self):
        for rid, expected in FROM_THE_BACKLOG.items():
            self.assertLessEqual(expected, set(self.roles[rid]["responsibilities"]), rid)

    def test_each_backlog_responsibility_is_held_by_the_role_the_backlog_gives_it_alone(self):
        for rid, expected in FROM_THE_BACKLOG.items():
            for r in expected:
                holders = {other for other, role in self.roles.items() if r in role["responsibilities"]}
                self.assertEqual(holders, {rid}, r)

    def test_every_role_may_author_a_change(self):
        for rid, role in self.roles.items():
            self.assertIn("author-change", role["responsibilities"], rid)

    def test_name_no_skills_until_the_skill_packs_exist(self):
        for rid, role in self.roles.items():
            self.assertNotIn("skills", role, rid)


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
    def test_every_role_validates(self):
        validator = _validator().Draft202012Validator(json.loads(SCHEMA.read_text(encoding="utf-8")))
        for name, doc in documents(ROLES).items():
            self.assertEqual([e.message for e in validator.iter_errors(doc)], [], name)


if __name__ == "__main__":
    unittest.main()
