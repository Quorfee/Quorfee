# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Tests for the bundle contract, contracts/bundle/ (M1-01.T1).

Checks that the schema is a well-formed JSON Schema document, and that the
worked example meets the contract's rules, including its integrity hash,
recomputed here over canonical JSON (RFC 8785). If the `jsonschema` package
is installed, the example is also validated against the schema. Without it
that test is skipped, except where QUORFEE_REQUIRE_JSONSCHEMA=1, as in CI,
which installs a pinned jsonschema so the test always runs there.

Run: python -m unittest scripts/contracts/test_bundle_contract.py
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
CONTRACT = ROOT / "contracts" / "bundle"
SCHEMA = CONTRACT / "bundle.schema.json"
EXAMPLE = CONTRACT / "examples" / "bundle.json"


def canonical_json(value) -> bytes:
    """RFC 8785 canonical JSON, for the value types a manifest holds.

    Strings, integers, booleans, null, arrays and objects. Object keys are
    sorted by their UTF-16 code units, as RFC 8785 says. Floats are refused:
    a manifest has none, and their canonical form needs more than this.
    """

    def enc(v) -> str:
        if isinstance(v, bool) or v is None:
            return json.dumps(v)
        if isinstance(v, int):
            return str(v)
        if isinstance(v, float):
            raise ValueError("floats are not part of a bundle manifest")
        if isinstance(v, str):
            return json.dumps(v, ensure_ascii=False)
        if isinstance(v, list):
            return "[" + ",".join(enc(x) for x in v) + "]"
        if isinstance(v, dict):
            keys = sorted(v, key=lambda k: k.encode("utf-16-be"))
            return "{" + ",".join(json.dumps(k, ensure_ascii=False) + ":" + enc(v[k]) for k in keys) + "}"
        raise TypeError(f"not a JSON value: {type(v).__name__}")

    return enc(value).encode("utf-8")


def integrity_of(manifest: dict) -> str:
    body = {k: v for k, v in manifest.items() if k != "integrity"}
    return hashlib.sha256(canonical_json(body)).hexdigest()


def load(path: Path):
    with path.open(encoding="utf-8") as f:
        return json.load(f)


class TheSchema(unittest.TestCase):
    def setUp(self):
        self.schema = load(SCHEMA)

    def test_is_draft_2020_12_with_an_id(self):
        self.assertEqual(self.schema["$schema"], "https://json-schema.org/draft/2020-12/schema")
        self.assertEqual(self.schema["$id"], "urn:quorfee:contract:bundle/1")

    def test_format_is_bundle_1(self):
        self.assertEqual(self.schema["properties"]["format"]["const"], "bundle/1")

    def test_every_pattern_compiles(self):
        def patterns(node):
            if isinstance(node, dict):
                for k, v in node.items():
                    if k == "pattern":
                        yield v
                    else:
                        yield from patterns(v)
            elif isinstance(node, list):
                for v in node:
                    yield from patterns(v)

        found = list(patterns(self.schema))
        self.assertGreaterEqual(len(found), 4)
        for p in found:
            re.compile(p)


class ThePathRule(unittest.TestCase):
    def setUp(self):
        self.path = re.compile(load(SCHEMA)["$defs"]["file"]["properties"]["path"]["pattern"])

    def test_allows_the_five_folders(self):
        for folder in ("contracts", "roles", "skills", "workflows", "templates"):
            self.assertRegex(f"{folder}/x/y.md", self.path)

    def test_refuses_anything_else(self):
        for bad in (
            "adapters/storage/x/manifest.json",
            "core/Engine.cs",
            "samples/x.md",
            "bundle.json",
            "/contracts/x.json",
            "contracts",
            "contracts/",
            "contracts//x.json",
            "contracts/../core/x",
            "contracts/./x",
            "contracts\\x.json",
            "contracts/a b.json",
        ):
            self.assertIsNone(self.path.fullmatch(bad), bad)


class TheWorkedExample(unittest.TestCase):
    def setUp(self):
        self.schema = load(SCHEMA)
        self.manifest = load(EXAMPLE)

    def test_integrity_hash_is_correct(self):
        self.assertEqual(self.manifest["integrity"]["sha256"], integrity_of(self.manifest))

    def test_any_change_breaks_the_integrity_hash(self):
        for change in (
            lambda m: m.__setitem__("version", "0.1.1"),
            lambda m: m.__setitem__("id", "a-fork"),
            lambda m: m["formats"].__setitem__("bundle", 2),
            lambda m: m["files"][0].__setitem__("sha256", "0" * 64),
            lambda m: m["files"].pop(),
        ):
            tampered = copy.deepcopy(self.manifest)
            change(tampered)
            self.assertNotEqual(tampered["integrity"]["sha256"], integrity_of(tampered))

    def test_file_hashes_match_the_documented_contents(self):
        expected = {
            "contracts/bundle/README.md": b"# Bundle\n",
            "contracts/bundle/bundle.schema.json": b"{}\n",
        }
        got = {f["path"]: f["sha256"] for f in self.manifest["files"]}
        self.assertEqual(got, {p: hashlib.sha256(b).hexdigest() for p, b in expected.items()})

    def test_files_are_sorted_by_utf8_bytes_with_no_case_clash(self):
        paths = [f["path"] for f in self.manifest["files"]]
        self.assertEqual(paths, sorted(paths, key=lambda p: p.encode("utf-8")))
        self.assertEqual(len({p.casefold() for p in paths}), len(paths))

    def test_meets_the_schema_patterns(self):
        props = self.schema["properties"]
        defs = self.schema["$defs"]
        self.assertEqual(self.manifest["format"], props["format"]["const"])
        self.assertRegex(self.manifest["id"], defs["id"]["pattern"])
        self.assertRegex(self.manifest["version"], props["version"]["pattern"])
        for kind, major in self.manifest["formats"].items():
            self.assertRegex(kind, defs["id"]["pattern"])
            self.assertIsInstance(major, int)
        for f in self.manifest["files"]:
            self.assertRegex(f["path"], defs["file"]["properties"]["path"]["pattern"])
            self.assertRegex(f["sha256"], defs["sha256"]["pattern"])

    def test_validates_against_the_schema(self):
        try:
            import jsonschema
        except ImportError:
            if os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1":
                self.fail("jsonschema is not installed, and CI needs this test to run")
            self.skipTest("jsonschema is not installed")
        jsonschema.Draft202012Validator.check_schema(self.schema)
        jsonschema.Draft202012Validator(self.schema).validate(self.manifest)


class TheCanonicalForm(unittest.TestCase):
    def test_sorts_keys_and_drops_whitespace(self):
        self.assertEqual(
            canonical_json({"b": [1, "x"], "a": {"d": None, "c": True}}), b'{"a":{"c":true,"d":null},"b":[1,"x"]}'
        )

    def test_keeps_non_ascii_text_as_utf8(self):
        self.assertEqual(canonical_json({"k": "é"}), '{"k":"é"}'.encode("utf-8"))

    def test_refuses_floats(self):
        with self.assertRaises(ValueError):
            canonical_json({"x": 1.5})


if __name__ == "__main__":
    unittest.main()
