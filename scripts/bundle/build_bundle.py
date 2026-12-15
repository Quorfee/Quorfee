# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Build a Quorfee bundle release from this repository (M1-01.T2; the contract is contracts/bundle/).

A bundle is built from the areas `contracts`, `roles`, `skills`, `workflows` and `templates`, and nothing
else (ADR 0008). Each area's top-level README.md describes Quorfee's own repository, so it is left out. The
build is refused, with every problem named, when:

  - a path doesn't meet the contract's path rule, or two paths differ only in letter case;
  - a text file isn't UTF-8 or has a CR line ending;
  - a file is a link;
  - a term from a sample domain's term list (samples/<domain>/terms.txt) appears in any file;
  - a contract's schema has no `$id` of the form urn:quorfee:contract:<kind>/<major>.

The same inputs always give the same bytes, so a release can be rebuilt and compared.

Run:   python scripts/bundle/build_bundle.py --version 0.1.0 --out dist/bundle [--id quorfee] [--root .]
Tests: python -m unittest scripts/bundle/test_build_bundle.py
Exit:  0 built, 1 refused, 2 the arguments or the output folder aren't usable.

Standard library only.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import shutil
import sys
from pathlib import Path

FOLDERS = ("contracts", "roles", "skills", "workflows", "templates")
MANIFEST = "bundle.json"
FORMAT = "bundle/1"
TEXT_SUFFIXES = {".md", ".json", ".yml", ".yaml", ".txt"}
SCHEMA_ID = re.compile(r"^urn:quorfee:contract:([a-z](?:[a-z0-9]|-(?=[a-z0-9]))*)/([1-9][0-9]*)$")


class Refused(Exception):
    def __init__(self, problems: list[str]):
        super().__init__("\n".join(problems))
        self.problems = problems


def canonical_json(value) -> bytes:
    """RFC 8785 canonical JSON, for the value types a manifest holds (no floats)."""

    def enc(v) -> str:
        if isinstance(v, bool) or v is None:
            return json.dumps(v)
        if isinstance(v, int):
            return str(v)
        if isinstance(v, str):
            return json.dumps(v, ensure_ascii=False)
        if isinstance(v, list):
            return "[" + ",".join(enc(x) for x in v) + "]"
        if isinstance(v, dict):
            keys = sorted(v, key=lambda k: k.encode("utf-16-be"))
            return "{" + ",".join(json.dumps(k, ensure_ascii=False) + ":" + enc(v[k]) for k in keys) + "}"
        raise TypeError(f"a manifest can't hold {type(v).__name__}")

    return enc(value).encode("utf-8")


def integrity_of(manifest: dict) -> str:
    return hashlib.sha256(canonical_json({k: v for k, v in manifest.items() if k != "integrity"})).hexdigest()


def path_rule(root: Path) -> re.Pattern[str]:
    schema = json.loads((root / "contracts" / "bundle" / "bundle.schema.json").read_text(encoding="utf-8"))
    return re.compile(schema["$defs"]["file"]["properties"]["path"]["pattern"])


def sample_terms(root: Path) -> list[str]:
    terms: list[str] = []
    for terms_file in sorted((root / "samples").glob("*/terms.txt")):
        for line in terms_file.read_text(encoding="utf-8").splitlines():
            term = line.split("#", 1)[0].strip()
            if term:
                terms.append(term)
    return terms


def collect(root: Path) -> list[str]:
    """Every file the bundle takes, as paths relative to the repository root, sorted by UTF-8 bytes."""
    paths: list[str] = []
    problems: list[str] = []
    for folder in FOLDERS:
        area = root / folder
        if area.is_symlink():
            problems.append(f"{folder}: is a link; a bundle holds only ordinary files")
            continue
        if not area.is_dir():
            continue
        for path in sorted(area.rglob("*")):
            rel = path.relative_to(root).as_posix()
            if path.is_symlink():
                problems.append(f"{rel}: is a link; a bundle holds only ordinary files")
            elif path.is_file() and rel != f"{folder}/README.md":
                paths.append(rel)
    if problems:
        raise Refused(problems)
    return sorted(paths, key=lambda p: p.encode("utf-8"))


def check(root: Path, paths: list[str]) -> None:
    rule = path_rule(root)
    terms = [(t, re.compile(r"(?<![\w-])" + re.escape(t) + r"(?![\w-])", re.IGNORECASE)) for t in sample_terms(root)]
    problems: list[str] = []
    seen: dict[str, str] = {}
    for rel in paths:
        if not rule.fullmatch(rel):
            problems.append(f"{rel}: isn't a path a bundle may hold (contracts/bundle, rule 1)")
        if rel.casefold() in seen:
            problems.append(f"{rel}: differs from {seen[rel.casefold()]} only in letter case")
        seen.setdefault(rel.casefold(), rel)
        data = (root / rel).read_bytes()
        is_text = Path(rel).suffix.lower() in TEXT_SUFFIXES
        try:
            text = data.decode("utf-8")
        except UnicodeDecodeError:
            if is_text:
                problems.append(f"{rel}: isn't UTF-8")
            text = data.decode("utf-8", errors="replace")
        if is_text and b"\r" in data:
            problems.append(f"{rel}: has a CR line ending; bundle text files use LF only")
        for term, pattern in terms:
            for n, line in enumerate(text.splitlines(), 1):
                if pattern.search(line):
                    problems.append(f"{rel}:{n}: names the sample-domain term `{term}`; the bundle holds none")
    if problems:
        raise Refused(problems)


def formats(root: Path) -> dict[str, int]:
    found: dict[str, int] = {}
    problems: list[str] = []
    for schema_file in sorted((root / "contracts").glob("*/*.schema.json")):
        rel = schema_file.relative_to(root).as_posix()
        schema_id = json.loads(schema_file.read_text(encoding="utf-8")).get("$id", "")
        m = SCHEMA_ID.fullmatch(schema_id)
        if not m:
            problems.append(f"{rel}: its $id `{schema_id}` isn't urn:quorfee:contract:<kind>/<major>")
            continue
        kind, major = m.group(1), int(m.group(2))
        if found.get(kind, major) != major:
            problems.append(f"{rel}: a second major version of `{kind}`; a bundle carries one")
        found[kind] = major
    if problems:
        raise Refused(problems)
    return found


def build(root: Path, out: Path, bundle_id: str, version: str) -> dict:
    paths = collect(root)
    check(root, paths)
    manifest = {
        "format": FORMAT,
        "id": bundle_id,
        "version": version,
        "formats": dict(sorted(formats(root).items())),
        "files": [{"path": p, "sha256": hashlib.sha256((root / p).read_bytes()).hexdigest()} for p in paths],
    }
    manifest["integrity"] = {"sha256": integrity_of(manifest)}
    out.mkdir(parents=True, exist_ok=True)
    for p in paths:
        target = out / p
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(root / p, target)
    (out / MANIFEST).write_text(
        json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8", newline="\n"
    )
    return manifest


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Build a Quorfee bundle release from this repository.")
    parser.add_argument("--version", required=True, help="the release version, in semantic versioning")
    parser.add_argument("--out", required=True, type=Path, help="an empty or new folder to build into")
    parser.add_argument("--id", default="quorfee", help="the bundle's id (default: quorfee)")
    parser.add_argument("--root", default=Path(__file__).resolve().parents[2], type=Path, help="the repository root")
    args = parser.parse_args(argv)

    schema = json.loads((args.root / "contracts" / "bundle" / "bundle.schema.json").read_text(encoding="utf-8"))
    if not re.fullmatch(schema["properties"]["version"]["pattern"], args.version):
        print(f"`{args.version}` isn't a semantic version the bundle contract allows, such as 1.2.0.", file=sys.stderr)
        return 2
    if not re.fullmatch(schema["$defs"]["id"]["pattern"], args.id):
        print(f"`{args.id}` isn't a lower-case id such as quorfee.", file=sys.stderr)
        return 2
    if args.out.exists() and (not args.out.is_dir() or any(args.out.iterdir())):
        print(f"{args.out} must be a new or empty folder.", file=sys.stderr)
        return 2

    try:
        manifest = build(args.root.resolve(), args.out, args.id, args.version)
    except Refused as refused:
        for problem in refused.problems:
            print(f"REFUSED {problem}")
        print(f"\n{len(refused.problems)} problem(s). Nothing was built.")
        return 1
    print(
        f"Built {manifest['id']} {manifest['version']}: {len(manifest['files'])} files, integrity {manifest['integrity']['sha256']}"
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
