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
import shutil
import tempfile
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]

_spec = importlib.util.spec_from_file_location("build_bundle", HERE / "build_bundle.py")
build_bundle = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(build_bundle)

# Terms the golf society sample is described with in EXAMPLES.md, so V2's scan checks something before any
# samples/<domain>/terms.txt exists (M1-01.T4). Test input only: they are scanned for, never shipped.
NAMED_SAMPLE_TERMS = ["golf", "golfer", "golf society", "golfer age", "nickname"]


def fake_repo(base: Path) -> Path:
    """A small repository with the real bundle contract, REUSE.toml and licence texts, a file in three areas, and
    each of those areas' LICENSE."""
    root = base / "repo"
    (root / "contracts" / "bundle").mkdir(parents=True)
    shutil.copyfile(
        REPO / "contracts" / "bundle" / "bundle.schema.json", root / "contracts" / "bundle" / "bundle.schema.json"
    )
    shutil.copyfile(REPO / "REUSE.toml", root / "REUSE.toml")
    shutil.copytree(REPO / "LICENSES", root / "LICENSES")
    for folder in build_bundle.FOLDERS:
        (root / folder).mkdir(exist_ok=True)
        (root / folder / "README.md").write_text(f"# {folder}: about Quorfee's own repository\n")
    (root / "roles" / "example-role.md").write_text("---\nformat: role/1\n---\n# Example role\n")
    (root / "skills" / "example-skill").mkdir()
    (root / "skills" / "example-skill" / "skill.md").write_text("# Example skill\n")
    for folder in ("contracts", "roles", "skills"):
        shutil.copyfile(REPO / "LICENSES" / "MPL-2.0.txt", root / folder / "LICENSE")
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
            [
                "contracts/LICENSE",
                "contracts/bundle/bundle.schema.json",
                "roles/LICENSE",
                "roles/example-role.md",
                "skills/LICENSE",
                "skills/example-skill/skill.md",
            ],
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

    def test_refuses_a_version_or_an_id_over_the_schemas_length_limit(self):
        schema = build_bundle.schema_of(self.root)
        too_long_version = "1.0.0-" + "a" * (schema["properties"]["version"]["maxLength"] - 5)
        too_long_id = "q" * (schema["$defs"]["id"]["maxLength"] + 1)
        self.assertRegex(too_long_version, schema["properties"]["version"]["pattern"])
        with self.assertRaises(build_bundle.Refused) as caught:
            build_bundle.build(self.root, self.out, "quorfee", too_long_version)
        self.assertIn(
            f"at most {schema['properties']['version']['maxLength']} characters", caught.exception.problems[0]
        )
        with self.assertRaises(build_bundle.Refused):
            build_bundle.build(self.root, self.out, too_long_id, "1.0.0")
        self.assertFalse(self.out.exists())
        for args in (["--version", too_long_version], ["--version", "1.0.0", "--id", too_long_id]):
            self.assertEqual(build_bundle.main(["--root", str(self.root), "--out", str(self.out), *args]), 2, args)

    def test_builds_at_the_schemas_length_limits(self):
        schema = build_bundle.schema_of(self.root)
        version = "1.0.0-" + "a" * (schema["properties"]["version"]["maxLength"] - 6)
        bundle_id = "q" * schema["$defs"]["id"]["maxLength"]
        name = "templates/" + "t" * (schema["$defs"]["file"]["properties"]["path"]["maxLength"] - len("templates/"))
        (self.root / name).write_text("# At the limit\n")
        shutil.copyfile(REPO / "templates" / "LICENSE", self.root / "templates" / "LICENSE")
        manifest = build_bundle.build(self.root, self.out, bundle_id, version)
        self.assertIn(name, [f["path"] for f in manifest["files"]])

    def test_refuses_a_path_over_the_schemas_length_limit(self):
        limit = build_bundle.schema_of(self.root)["$defs"]["file"]["properties"]["path"]["maxLength"]
        name = "templates/" + "t" * (limit + 1 - len("templates/"))
        (self.root / name).write_text("# Too long\n")
        with self.assertRaises(build_bundle.Refused) as caught:
            self.build()
        self.assertIn(f"{name}: isn't a path a bundle may hold", caught.exception.problems[0])

    def test_refuses_a_contract_kind_over_the_schemas_length_limit(self):
        kind = "k" * (build_bundle.schema_of(self.root)["$defs"]["id"]["maxLength"] + 1)
        (self.root / "contracts" / "other").mkdir()
        (self.root / "contracts" / "other" / "other.schema.json").write_text(
            json.dumps({"$id": f"urn:quorfee:contract:{kind}/1"}) + "\n"
        )
        with self.assertRaises(build_bundle.Refused) as caught:
            self.build()
        self.assertIn(f"its kind `{kind}` is longer than", caught.exception.problems[0])

    def test_refuses_a_sample_domain_term_in_a_path(self):
        (self.root / "templates" / "widget-list.md").write_text("# A list\n")
        with self.assertRaises(build_bundle.Refused) as caught:
            self.build()
        self.assertIn(
            "templates/widget-list.md: its path names the sample-domain term `widget`", caught.exception.problems[0]
        )

    def test_the_manifest_on_disk_is_what_build_returns(self):
        manifest = self.build()
        self.assertEqual(json.loads((self.out / "bundle.json").read_text(encoding="utf-8")), manifest)

    def test_refuses_a_folder_with_files_and_no_licence(self):
        (self.root / "roles" / "LICENSE").unlink()
        with self.assertRaises(build_bundle.Refused) as caught:
            self.build()
        self.assertEqual(
            caught.exception.problems,
            ["roles/LICENSE: missing; every folder a bundle ships carries its licence, here MPL-2.0"],
        )

    def test_refuses_a_licence_other_than_the_one_reuse_gives_the_folder(self):
        shutil.copyfile(REPO / "LICENSES" / "MIT-0.txt", self.root / "skills" / "LICENSE")
        (self.root / "templates" / "example-template.md").write_text("# Example template\n")
        shutil.copyfile(REPO / "LICENSES" / "MPL-2.0.txt", self.root / "templates" / "LICENSE")
        with self.assertRaises(build_bundle.Refused) as caught:
            self.build()
        self.assertEqual(
            caught.exception.problems,
            [
                "skills/LICENSE: isn't the text of MPL-2.0, the licence REUSE.toml gives skills/",
                "templates/LICENSE: isn't the text of MIT-0, the licence REUSE.toml gives templates/",
            ],
        )

    def test_refuses_a_licence_text_that_has_been_changed(self):
        licence = self.root / "contracts" / "LICENSE"
        licence.write_text(licence.read_text(encoding="utf-8").replace("Mozilla", "Other", 1), encoding="utf-8")
        with self.assertRaises(build_bundle.Refused) as caught:
            self.build()
        self.assertIn("contracts/LICENSE: isn't the text of MPL-2.0", caught.exception.problems[0])

    def test_takes_a_licence_with_its_copyright_line_filled_in(self):
        (self.root / "templates" / "example-template.md").write_text("# Example template\n")
        mit0 = (REPO / "LICENSES" / "MIT-0.txt").read_text(encoding="utf-8")
        self.assertIn("<YEAR> <COPYRIGHT HOLDER>", mit0)
        (self.root / "templates" / "LICENSE").write_text(
            mit0.replace("<YEAR> <COPYRIGHT HOLDER>", "2026 Someone"), encoding="utf-8"
        )
        manifest = self.build()
        self.assertIn("templates/LICENSE", [f["path"] for f in manifest["files"]])

    def test_a_folder_with_no_files_needs_no_licence(self):
        manifest = self.build()
        self.assertFalse(any(f["path"].startswith(("templates/", "workflows/")) for f in manifest["files"]))

    def test_refuses_without_reuse_toml(self):
        (self.root / "REUSE.toml").unlink()
        with self.assertRaises(build_bundle.Refused) as caught:
            self.build()
        self.assertIn("REUSE.toml: missing", caught.exception.problems[0])

    def test_main_refuses_a_bad_version_or_a_used_folder(self):
        self.assertEqual(build_bundle.main(["--root", str(self.root), "--out", str(self.out), "--version", "1.0"]), 2)
        self.out.mkdir()
        (self.out / "x").write_text("x")
        self.assertEqual(build_bundle.main(["--root", str(self.root), "--out", str(self.out), "--version", "1.0.0"]), 2)


class TheSampleTermScan(unittest.TestCase):
    """A sample-domain term is found in any letter case, as a plural, and inside hyphenated or underscored words."""

    def finds(self, term: str, text: str) -> bool:
        return build_bundle.term_pattern(term).search(text) is not None

    def test_finds_the_term_in_any_letter_case(self):
        self.assertTrue(self.finds("widget", "Count every Widget."))
        self.assertTrue(self.finds("widget", "WIDGET"))

    def test_finds_plurals(self):
        self.assertTrue(self.finds("widget", "two widgets"))
        self.assertTrue(self.finds("box", "the boxes"))
        self.assertTrue(self.finds("society", "two societies"))
        self.assertTrue(self.finds("society", "one society"))
        self.assertTrue(self.finds("day", "on days off"))

    def test_finds_hyphenated_and_underscored_forms(self):
        self.assertTrue(self.finds("widget", "a widget-based screen"))
        self.assertTrue(self.finds("widget", "a super-widget"))
        self.assertTrue(self.finds("widget", "templates/widget_list.md"))
        self.assertTrue(self.finds("widget", "skills/widgets/skill.md"))

    def test_finds_a_term_of_several_words_however_its_words_are_joined(self):
        for text in ("Golf Society", "golf-society", "golf_society", "golf  societies", "golf-societies.md"):
            self.assertTrue(self.finds("golf society", text), text)
        self.assertTrue(self.finds("golf-society", "the golf society"))

    def test_leaves_other_words_alone(self):
        self.assertFalse(self.finds("widget", "widgetry"))
        self.assertFalse(self.finds("widget", "a gadget"))
        self.assertFalse(self.finds("box", "boxer"))
        self.assertFalse(self.finds("age", "a page or an agent"))
        self.assertFalse(self.finds("golf society", "golf and society"))


class TheLicenceMap(unittest.TestCase):
    """A path's licence, read from REUSE.toml as REUSE reads it: the last matching annotation wins."""

    def test_globs_match_as_reuse_says(self):
        self.assertTrue(build_bundle.glob_pattern("**").fullmatch("roles/a/b.md"))
        self.assertTrue(build_bundle.glob_pattern("templates/**").fullmatch("templates/a/b.md"))
        self.assertTrue(build_bundle.glob_pattern("*.md").fullmatch("README.md"))
        self.assertFalse(build_bundle.glob_pattern("*.md").fullmatch("roles/README.md"))
        self.assertFalse(build_bundle.glob_pattern("templates/**").fullmatch("templatesx/a.md"))

    def test_this_repositorys_bundle_folders(self):
        for folder in ("contracts", "roles", "skills", "workflows"):
            self.assertEqual(build_bundle.licence_of(REPO, f"{folder}/LICENSE"), "MPL-2.0", folder)
        self.assertEqual(build_bundle.licence_of(REPO, "templates/LICENSE"), "MIT-0")


class TheCanonicalJson(unittest.TestCase):
    """The builder's canonical JSON, checked against values worked out without it: RFC 8785's own examples and the
    bundle contract's worked example."""

    def test_rfc_8785_section_3_2_2_without_its_numbers(self):
        # The manifest holds no floating-point numbers, so the builder doesn't encode them; the rest is the RFC's.
        value = json.loads(r"""{
          "string": "\u20ac$\u000F\u000aA'\u0042\u0022\u005c\\\"\/",
          "literals": [null, true, false]
        }""")
        expected = r"""{"literals":[null,true,false],"string":"€$\u000f\nA'B\"\\\\\"/"}"""
        self.assertEqual(build_bundle.canonical_json(value), expected.encode("utf-8"))

    def test_rfc_8785_section_3_2_3_sorts_keys_by_utf_16_code_units(self):
        value = json.loads(r"""{
          "\u20ac": "Euro Sign",
          "\r": "Carriage Return",
          "\ufb33": "Hebrew Letter Dalet With Dagesh",
          "1": "One",
          "\ud83d\ude00": "Emoji: Grinning Face",
          "\u0080": "Control",
          "\u00f6": "Latin Small Letter O With Diaeresis"
        }""")
        expected = (
            '{"\\r":"Carriage Return","1":"One","\u0080":"Control",'
            '"\u00f6":"Latin Small Letter O With Diaeresis","\u20ac":"Euro Sign",'
            '"\U0001f600":"Emoji: Grinning Face","\ufb33":"Hebrew Letter Dalet With Dagesh"}'
        )
        self.assertEqual(build_bundle.canonical_json(value), expected.encode("utf-8"))

    def test_keeps_non_ascii_text_as_utf_8_and_escapes_only_control_characters(self):
        value = {"note": "Grüße, 日本, \U0001f600, tab\there, \u001f, \u007f"}
        expected = '{"note":"Grüße, 日本, \U0001f600, tab\\there, \\u001f, \u007f"}'
        self.assertEqual(build_bundle.canonical_json(value), expected.encode("utf-8"))

    def test_the_contracts_worked_example(self):
        example = json.loads((REPO / "contracts" / "bundle" / "examples" / "bundle.json").read_text(encoding="utf-8"))
        self.assertEqual(build_bundle.integrity_of(example), example["integrity"]["sha256"])
        self.assertEqual(
            [f["sha256"] for f in example["files"]],
            [hashlib.sha256(b"# Bundle\n").hexdigest(), hashlib.sha256(b"{}\n").hexdigest()],
        )


class ThisRepositorysBundle(unittest.TestCase):
    """M1-01.V2 (Contract): the bundle built from this repository validates against its schema, contains no
    adapter, and a scan finds no sample-domain term from samples/."""

    @classmethod
    def setUpClass(cls):
        cls._tmp = tempfile.TemporaryDirectory()
        cls.out = Path(cls._tmp.name) / "bundle"
        cls.terms = build_bundle.sample_terms(REPO) + NAMED_SAMPLE_TERMS
        cls.manifest = build_bundle.build(REPO, cls.out, "quorfee", "0.0.0-test", terms=cls.terms)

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
        written = json.loads((self.out / "bundle.json").read_text(encoding="utf-8"))
        jsonschema.Draft202012Validator(schema).validate(written)

    def test_contains_no_adapter(self):
        for f in self.manifest["files"]:
            self.assertIn(f["path"].split("/")[0], build_bundle.FOLDERS)
            self.assertNotIn("adapters", f["path"].split("/"))

    def test_holds_no_sample_domain_term(self):
        self.assertTrue(self.terms, "the scan has no terms to look for")
        for f in self.manifest["files"]:
            text = (self.out / f["path"]).read_text(encoding="utf-8", errors="replace")
            for term in self.terms:
                pattern = build_bundle.term_pattern(term)
                self.assertIsNone(pattern.search(f["path"]), (f["path"], term))
                self.assertIsNone(pattern.search(text), (f["path"], term))

    def test_carries_the_licence_of_each_folder_it_ships(self):
        shipped = {f["path"].split("/")[0] for f in self.manifest["files"]}
        self.assertEqual(shipped, set(build_bundle.FOLDERS))
        for folder in shipped:
            licence = build_bundle.licence_of(REPO, f"{folder}/LICENSE")
            text = (REPO / "LICENSES" / f"{licence}.txt").read_text(encoding="utf-8")
            self.assertRegex(text, r"\S")
            self.assertTrue(
                build_bundle.licence_text(text).fullmatch((self.out / folder / "LICENSE").read_text(encoding="utf-8")),
                folder,
            )

    def test_carries_the_bundle_contract(self):
        self.assertEqual(self.manifest["formats"].get("bundle"), 1)
        self.assertIn("contracts/bundle/bundle.schema.json", [f["path"] for f in self.manifest["files"]])


if __name__ == "__main__":
    unittest.main()
