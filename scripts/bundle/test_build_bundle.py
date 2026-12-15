# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Tests for the bundle builder, and M1-01.V2 on a bundle built from this repository.

Run: python -m unittest scripts/bundle/test_build_bundle.py
"""

from __future__ import annotations

import hashlib
import importlib.util
import json
import os
import re
import shutil
import tempfile
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]

_spec = importlib.util.spec_from_file_location("build_bundle", HERE / "build_bundle.py")
build_bundle = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(build_bundle)


def fake_repo(base: Path) -> Path:
    """A small repository with the real bundle contract and one file in each area."""
    root = base / "repo"
    (root / "contracts" / "bundle").mkdir(parents=True)
    shutil.copyfile(
        REPO / "contracts" / "bundle" / "bundle.schema.json", root / "contracts" / "bundle" / "bundle.schema.json"
    )
    for folder in build_bundle.FOLDERS:
        (root / folder).mkdir(exist_ok=True)
        (root / folder / "README.md").write_text(f"# {folder}: about Quorfee's own repository\n")
    (root / "roles" / "example-role.md").write_text("---\nformat: role/1\n---\n# Example role\n")
    (root / "skills" / "example-skill").mkdir()
    (root / "skills" / "example-skill" / "skill.md").write_text("# Example skill\n")
    (root / "samples" / "example-domain").mkdir(parents=True)
    (root / "samples" / "example-domain" / "terms.txt").write_text("# the domain's terms\nwidget\n")
    (root / "adapters" / "storage" / "example").mkdir(parents=True)
    (root / "adapters" / "storage" / "example" / "manifest.json").write_text("{}\n")
    return root


def verify(out: Path) -> dict:
    """The checks a release must pass: the contract's rules, file hashes and the integrity hash."""
    manifest = json.loads((out / "bundle.json").read_text(encoding="utf-8"))
    schema = json.loads((REPO / "contracts" / "bundle" / "bundle.schema.json").read_text(encoding="utf-8"))
    assert manifest["format"] == schema["properties"]["format"]["const"]
    assert manifest["integrity"]["sha256"] == build_bundle.integrity_of(manifest)
    on_disk = sorted(p.relative_to(out).as_posix() for p in out.rglob("*") if p.is_file() and p != out / "bundle.json")
    listed = [f["path"] for f in manifest["files"]]
    assert listed == sorted(listed, key=lambda p: p.encode("utf-8"))
    assert sorted(listed) == sorted(on_disk), (listed, on_disk)
    for f in manifest["files"]:
        assert hashlib.sha256((out / f["path"]).read_bytes()).hexdigest() == f["sha256"], f["path"]
    assert {p.name for p in out.iterdir()} <= {"bundle.json", *build_bundle.FOLDERS}
    return manifest


class TheBuilder(unittest.TestCase):
    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory()
        self.base = Path(self._tmp.name)
        self.root = fake_repo(self.base)
        self.out = self.base / "out"

    def tearDown(self):
        self._tmp.cleanup()

    def build(self, out=None):
        return build_bundle.build(self.root, out or self.out, "quorfee", "1.0.0")

    def test_builds_a_valid_release_from_the_five_areas_only(self):
        manifest = self.build()
        verify(self.out)
        self.assertEqual(
            [f["path"] for f in manifest["files"]],
            ["contracts/bundle/bundle.schema.json", "roles/example-role.md", "skills/example-skill/skill.md"],
        )
        self.assertEqual(manifest["formats"], {"bundle": 1})
        self.assertFalse((self.out / "adapters").exists())
        self.assertFalse((self.out / "samples").exists())

    def test_leaves_out_each_areas_own_readme(self):
        self.build()
        for folder in build_bundle.FOLDERS:
            self.assertFalse((self.out / folder / "README.md").exists(), folder)

    def test_the_same_inputs_give_the_same_bytes(self):
        a = self.build(self.base / "a")
        b = self.build(self.base / "b")
        self.assertEqual(a, b)
        self.assertEqual((self.base / "a" / "bundle.json").read_bytes(), (self.base / "b" / "bundle.json").read_bytes())

    def test_refuses_a_sample_domain_term(self):
        (self.root / "skills" / "example-skill" / "skill.md").write_text("# Example skill\n\nCount every Widget.\n")
        with self.assertRaises(build_bundle.Refused) as caught:
            self.build()
        self.assertIn(
            "skills/example-skill/skill.md:3: names the sample-domain term `widget`", caught.exception.problems[0]
        )

    def test_refuses_a_cr_line_ending(self):
        (self.root / "roles" / "example-role.md").write_bytes(b"# Example role\r\n")
        with self.assertRaises(build_bundle.Refused) as caught:
            self.build()
        self.assertIn("CR line ending", caught.exception.problems[0])

    def test_refuses_paths_that_differ_only_in_case(self):
        (self.root / "roles" / "Example-Role.md").write_text("# Again\n")
        if len(list((self.root / "roles").iterdir())) < 3:
            self.skipTest("this file system doesn't tell letter case apart")
        with self.assertRaises(build_bundle.Refused) as caught:
            self.build()
        self.assertTrue(any("only in letter case" in p for p in caught.exception.problems))

    def test_refuses_a_path_outside_the_contracts_rule(self):
        (self.root / "templates" / "a name with spaces.md").write_text("# Spaces\n")
        with self.assertRaises(build_bundle.Refused) as caught:
            self.build()
        self.assertIn("isn't a path a bundle may hold", caught.exception.problems[0])

    def test_refuses_a_link(self):
        try:
            (self.root / "workflows" / "link.md").symlink_to(self.root / "roles" / "example-role.md")
        except OSError:
            self.skipTest("this machine can't make links")
        with self.assertRaises(build_bundle.Refused) as caught:
            self.build()
        self.assertIn("workflows/link.md: is a link", caught.exception.problems[0])

    def test_refuses_a_schema_without_a_contract_id(self):
        (self.root / "contracts" / "other").mkdir()
        (self.root / "contracts" / "other" / "other.schema.json").write_text('{"$id": "https://example.org/other"}\n')
        with self.assertRaises(build_bundle.Refused) as caught:
            self.build()
        self.assertIn("isn't urn:quorfee:contract", caught.exception.problems[0])

    def test_main_refuses_a_bad_version_or_a_used_folder(self):
        self.assertEqual(build_bundle.main(["--root", str(self.root), "--out", str(self.out), "--version", "1.0"]), 2)
        self.out.mkdir()
        (self.out / "x").write_text("x")
        self.assertEqual(build_bundle.main(["--root", str(self.root), "--out", str(self.out), "--version", "1.0.0"]), 2)


class ThisRepositorysBundle(unittest.TestCase):
    """M1-01.V2 (Contract): the bundle built from this repository validates against its schema, contains no
    adapter, and a scan finds no sample-domain term from samples/."""

    @classmethod
    def setUpClass(cls):
        cls._tmp = tempfile.TemporaryDirectory()
        cls.out = Path(cls._tmp.name) / "bundle"
        cls.manifest = build_bundle.build(REPO, cls.out, "quorfee", "0.0.0-test")

    @classmethod
    def tearDownClass(cls):
        cls._tmp.cleanup()

    def test_meets_the_contract(self):
        verify(self.out)

    def test_validates_against_the_schema(self):
        try:
            import jsonschema
        except ImportError:
            if os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1":
                self.fail("jsonschema is not installed, and CI needs this test to run")
            self.skipTest("jsonschema is not installed")
        schema = json.loads((REPO / "contracts" / "bundle" / "bundle.schema.json").read_text(encoding="utf-8"))
        jsonschema.Draft202012Validator(schema).validate(self.manifest)

    def test_contains_no_adapter(self):
        for f in self.manifest["files"]:
            self.assertIn(f["path"].split("/")[0], build_bundle.FOLDERS)
            self.assertNotIn("adapters", f["path"].split("/"))

    def test_holds_no_sample_domain_term(self):
        terms = build_bundle.sample_terms(REPO)
        for f in self.manifest["files"]:
            text = (self.out / f["path"]).read_text(encoding="utf-8", errors="replace")
            for term in terms:
                self.assertIsNone(
                    re.search(r"(?<![\w-])" + re.escape(term) + r"(?![\w-])", text, re.IGNORECASE), (f["path"], term)
                )

    def test_carries_the_bundle_contract(self):
        self.assertEqual(self.manifest["formats"].get("bundle"), 1)
        self.assertIn("contracts/bundle/bundle.schema.json", [f["path"] for f in self.manifest["files"]])


if __name__ == "__main__":
    unittest.main()
