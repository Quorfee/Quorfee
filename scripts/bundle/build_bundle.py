# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Build a Quorfee bundle release from this repository (M1-01.T2; the contract is contracts/bundle/).

A bundle is built from the areas `contracts`, `roles`, `skills`, `workflows` and `templates`, and nothing
else (ADR 0008). Each area's top-level README.md describes Quorfee's own repository, so it is left out. The
build is refused, with every problem named, when:

  - the version or the id doesn't meet the contract's pattern or length limit;
  - a path doesn't meet the contract's path rule or length limit, or two paths differ only in letter case;
  - a text file isn't UTF-8 or has a CR line ending;
  - a file is a link;
  - a term from a sample domain's term list (samples/<domain>/terms.txt) appears in any file or path, in any
    letter case, as a plural, or as part of a hyphenated or underscored word;
  - a contract's schema has no `$id` of the form urn:quorfee:contract:<kind>/<major>;
  - a folder the release holds files in has no LICENSE, or its LICENSE isn't the text of the licence REUSE.toml
    gives that folder (ADR 0012), as LICENSES/<id>.txt holds it.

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
import tomllib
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


class Rule:
    """A string rule from the contract's schema: its pattern, matched against the whole value, and its maxLength."""

    def __init__(self, definition: dict):
        self.pattern = re.compile(definition["pattern"])
        self.max_length = definition["maxLength"]

    def allows(self, value: str) -> bool:
        # JSON Schema's maxLength counts Unicode code points, as len() does.
        return len(value) <= self.max_length and self.pattern.fullmatch(value) is not None


def schema_of(root: Path) -> dict:
    return json.loads((root / "contracts" / "bundle" / "bundle.schema.json").read_text(encoding="utf-8"))


def rules(root: Path) -> dict[str, Rule]:
    """The contract's rules for a version, an id and a path, read from its schema so they can't drift from it."""
    schema = schema_of(root)
    return {
        "version": Rule(schema["properties"]["version"]),
        "id": Rule(schema["$defs"]["id"]),
        "path": Rule(schema["$defs"]["file"]["properties"]["path"]),
    }


def release_problems(root: Path, bundle_id: str, version: str) -> list[str]:
    """What is wrong with a release's id and version, as the contract's schema says. Empty when both are fine."""
    rule = rules(root)
    problems: list[str] = []
    if not rule["version"].allows(version):
        problems.append(
            f"`{version}` isn't a version the bundle contract allows: semantic versioning, such as 1.2.0, "
            f"of at most {rule['version'].max_length} characters"
        )
    if not rule["id"].allows(bundle_id):
        problems.append(
            f"`{bundle_id}` isn't an id the bundle contract allows: lower case, such as quorfee, "
            f"of at most {rule['id'].max_length} characters"
        )
    return problems


def term_pattern(term: str) -> re.Pattern[str]:
    """Finds a sample-domain term as a word of its own, whatever its letter case, also as a plural (widgets,
    boxes, societies) and as part of a hyphenated or underscored word (widget-list, super_widget). A term of
    several words, written with spaces, hyphens or underscores, matches with any of them between its words."""
    words = re.split(r"[\s_-]+", term.strip())
    last = words[-1]
    if re.search(r"[^aeiou]y$", last, re.IGNORECASE):
        last_form = re.escape(last[:-1]) + r"(?:y|ies)"
    else:
        last_form = re.escape(last) + r"(?:e?s)?"
    body = r"[\s_-]+".join([*(re.escape(w) for w in words[:-1]), last_form])
    # A boundary is anything but a letter or a digit, so a hyphen or an underscore ends a word too.
    return re.compile(r"(?<![^\W_])" + body + r"(?![^\W_])", re.IGNORECASE)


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


def check(root: Path, paths: list[str], terms: list[str] | None = None) -> None:
    rule = rules(root)["path"]
    patterns = [(t, term_pattern(t)) for t in (sample_terms(root) if terms is None else terms)]
    problems: list[str] = []
    seen: dict[str, str] = {}
    for rel in paths:
        if not rule.allows(rel):
            problems.append(
                f"{rel}: isn't a path a bundle may hold (contracts/bundle, rule 1, at most {rule.max_length} characters)"
            )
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
        for term, pattern in patterns:
            if pattern.search(rel):
                problems.append(f"{rel}: its path names the sample-domain term `{term}`; the bundle holds none")
            for n, line in enumerate(text.splitlines(), 1):
                if pattern.search(line):
                    problems.append(f"{rel}:{n}: names the sample-domain term `{term}`; the bundle holds none")
    if problems:
        raise Refused(problems)


def glob_pattern(glob: str) -> re.Pattern[str]:
    """A REUSE.toml path glob as a regular expression: `**` matches across folders, `*` within one."""
    parts = re.split(r"(\*\*|\*)", glob)
    return re.compile("".join(".*" if p == "**" else "[^/]*" if p == "*" else re.escape(p) for p in parts))


def licence_of(root: Path, rel: str) -> str | None:
    """The SPDX licence id REUSE.toml gives a path: the last annotation whose path matches it, as REUSE says."""
    reuse = tomllib.loads((root / "REUSE.toml").read_text(encoding="utf-8"))
    found = None
    for annotation in reuse.get("annotations", []):
        globs = annotation["path"] if isinstance(annotation["path"], list) else [annotation["path"]]
        if any(glob_pattern(g).fullmatch(rel) for g in globs):
            found = annotation["SPDX-License-Identifier"]
    return found


def licence_text(template: str) -> re.Pattern[str]:
    """A licence's text from LICENSES/, where a placeholder such as <YEAR> or <COPYRIGHT HOLDER> may be filled in
    with anything on its line."""
    parts = re.split(r"(<[A-Z][A-Z ]*>)", template)
    return re.compile("".join("[^\n]+" if re.fullmatch(r"<[A-Z][A-Z ]*>", p) else re.escape(p) for p in parts))


def check_licences(root: Path, paths: list[str]) -> None:
    """Each folder the release holds files in carries its LICENSE, with the licence REUSE.toml gives the folder."""
    if not (root / "REUSE.toml").is_file():
        raise Refused(["REUSE.toml: missing, so no folder's licence can be checked (ADR 0012)"])
    problems: list[str] = []
    for folder in FOLDERS:
        if not any(p.startswith(f"{folder}/") for p in paths):
            continue
        rel = f"{folder}/LICENSE"
        licence = licence_of(root, rel)
        if licence is None:
            problems.append(f"{folder}/: REUSE.toml gives it no licence")
            continue
        if rel not in paths:
            problems.append(f"{rel}: missing; every folder a bundle ships carries its licence, here {licence}")
            continue
        template = root / "LICENSES" / f"{licence}.txt"
        if not template.is_file():
            problems.append(f"{rel}: LICENSES/{licence}.txt, the text of {licence}, isn't in the repository")
        elif not licence_text(template.read_text(encoding="utf-8")).fullmatch((root / rel).read_text(encoding="utf-8")):
            problems.append(f"{rel}: isn't the text of {licence}, the licence REUSE.toml gives {folder}/")
    if problems:
        raise Refused(problems)


def formats(root: Path) -> dict[str, int]:
    kind_rule = rules(root)["id"]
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
        if not kind_rule.allows(kind):
            problems.append(
                f"{rel}: its kind `{kind}` is longer than the {kind_rule.max_length} characters a kind may be"
            )
            continue
        if found.get(kind, major) != major:
            problems.append(f"{rel}: a second major version of `{kind}`; a bundle carries one")
        found[kind] = major
    if problems:
        raise Refused(problems)
    return found


def build(root: Path, out: Path, bundle_id: str, version: str, terms: list[str] | None = None) -> dict:
    """Builds a release into `out`. `terms` replaces the sample domains' term lists, for tests."""
    problems = release_problems(root, bundle_id, version)
    if problems:
        raise Refused(problems)
    paths = collect(root)
    check(root, paths, terms)
    check_licences(root, paths)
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

    problems = release_problems(args.root, args.id, args.version)
    if problems:
        for problem in problems:
            print(f"{problem}.", file=sys.stderr)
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
