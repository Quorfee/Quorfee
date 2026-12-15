# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Check Quorfee's repository against its layout's dependency rule (M0-03.T1).

The rule is ADR 0008's (decisions/0008-quorfee-repository-layout.md), with the
containment rules of ADR 0001 that name "M0-03's dependency-rule check". This
script fails, and names each breach, when:

  - a file in an area references a path in an area it may not depend on
    (for example `core/` naming `adapters/...`, or an adapter naming `core/`);
  - an adapter references another adapter's folder;
  - `core/` names an adapter id, or `core/` or `workflows/` names a role id;
  - a sample-domain term appears in `core/`, `contracts/`, `roles/`,
    `skills/`, `workflows/` or `templates/`;
  - a .NET project, source or package file sits outside `core/`, an adapter's
    own folder, or the support areas.

"Depends on" means names a path in, references, imports, includes or builds
from. Each area's top-level README.md is documentation for people that
describes the rule, so it is not checked.

Run:   python scripts/layout/check_layout.py [--root PATH]
Tests: python -m unittest scripts/layout/test_check_layout.py
Exit:  0 no breach, 1 one or more breaches, 2 the root is not usable.

Standard library only.
"""

from __future__ import annotations

import argparse
import os
import re
import sys
from dataclasses import dataclass
from pathlib import Path, PurePosixPath

ADR = "ADR 0008"

# The areas the rule governs, and the areas each may depend on besides itself.
# A dependency on any other area, the support areas included, is a breach.
GOVERNED: dict[str, set[str]] = {
    "contracts": set(),
    "core": {"contracts"},
    "adapters": {"contracts"},
    "roles": {"contracts", "skills"},
    "skills": {"contracts"},
    "workflows": {"contracts"},
    "templates": {"contracts"},
    "samples": {"contracts"},
    "conformance": {"contracts", "samples"},
}

# Areas whose tests may read `samples/` as test input, and nothing else of it.
SAMPLES_AS_TEST_INPUT = {"core", "adapters"}

# Support areas: they may read anything, and nothing may depend on them.
SUPPORT = {"scripts", "spikes", "docs"}

ALL_AREAS = set(GOVERNED) | SUPPORT

# Areas where no sample-domain term may appear.
NO_SAMPLE_TERMS = {"core", "contracts", "roles", "skills", "workflows", "templates"}

# The one provider name the core may know: a route in the core, not an
# adapter (ADR 0007).
ALLOWED_IN_CORE = {"host"}

# .NET project, source and package files. Allowed only in `core/`, in an
# adapter's own folder (an adapter may be written in .NET), and in the
# support areas (ADR 0001 rule 3, ADR 0008).
DOTNET_SUFFIXES = {
    ".csproj",
    ".fsproj",
    ".vbproj",
    ".sln",
    ".slnx",
    ".slnf",
    ".cs",
    ".fs",
    ".fsx",
    ".vb",
    ".razor",
    ".cshtml",
    ".props",
    ".targets",
    ".nupkg",
    ".nuspec",
}
DOTNET_NAMES = {"global.json", "nuget.config", "packages.lock.json"}

SKIP_DIRS = {"bin", "obj", "node_modules"}
MAX_BYTES = 2 * 1024 * 1024

_AREA_ALT = "|".join(sorted(ALL_AREAS, key=len, reverse=True))
# A path naming an area: optional ./ or ../ steps, then the area name and a
# separator. It must start a token, so `src/core/x` is not a reference to
# the root `core/`.
_PATH_REF = re.compile(r"(?<![\w.\-/\\])((?:\.\.?[/\\])*)(" + _AREA_ALT + r")[/\\]([\w.\-/\\]*)")

# Any relative path that climbs out of its folder, used inside adapters to
# catch `../other-adapter/...`, which names no area.
_REL_PATH = re.compile(r"(?<![\w.\-/\\])((?:\.\.[/\\])+)([\w.\-]+(?:[/\\][\w.\-]+)*)")


@dataclass(frozen=True)
class Breach:
    path: str
    line: int
    message: str

    def __str__(self) -> str:
        where = f"{self.path}:{self.line}" if self.line else self.path
        return f"BREACH {where}: {self.message}"


def _rel(root: Path, p: Path) -> PurePosixPath:
    return PurePosixPath(p.relative_to(root).as_posix())


def _area(rel: PurePosixPath) -> str | None:
    return rel.parts[0] if len(rel.parts) > 1 and rel.parts[0] in ALL_AREAS else None


def _adapter_folder(rel: PurePosixPath) -> PurePosixPath | None:
    """adapters/<capability>/<adapter-name>/ for a path inside an adapter."""
    if len(rel.parts) >= 4 and rel.parts[0] == "adapters":
        return PurePosixPath(*rel.parts[:3])
    return None


def _is_test(rel: PurePosixPath) -> bool:
    for part in rel.parts[1:-1]:
        low = part.lower()
        if low in {"test", "tests"} or low.endswith((".test", ".tests")):
            return True
    stem = rel.stem.lower()
    return stem.startswith("test_") or stem.endswith(("_test", ".test", "tests"))


def _is_area_readme(rel: PurePosixPath) -> bool:
    return len(rel.parts) == 2 and rel.parts[1].lower() == "readme.md"


def _files(root: Path):
    for dirpath, dirnames, filenames in os.walk(root):
        dirnames[:] = sorted(d for d in dirnames if not d.startswith(".") and d not in SKIP_DIRS)
        for name in sorted(filenames):
            yield Path(dirpath) / name


def _read(path: Path) -> str | None:
    try:
        if path.stat().st_size > MAX_BYTES:
            return None
        return path.read_text(encoding="utf-8")
    except (UnicodeDecodeError, OSError):
        return None


def _ids(root: Path) -> tuple[set[str], set[str], set[str]]:
    """Adapter ids, role ids and sample-domain terms, read from the tree."""
    adapters: set[str] = set()
    base = root / "adapters"
    if base.is_dir():
        for cap in base.iterdir():
            if cap.is_dir() and not cap.name.startswith("."):
                adapters |= {a.name for a in cap.iterdir() if a.is_dir() and not a.name.startswith(".")}
    roles: set[str] = set()
    base = root / "roles"
    if base.is_dir():
        roles = {p.stem for p in base.rglob("*.md") if p.name.lower() != "readme.md"}
    terms: set[str] = set()
    base = root / "samples"
    if base.is_dir():
        for terms_file in sorted(base.glob("*/terms.txt")):
            for raw in terms_file.read_text(encoding="utf-8").splitlines():
                term = raw.strip()
                if term and not term.startswith("#"):
                    terms.add(term)
    return adapters - ALLOWED_IN_CORE, roles, terms


def _word(term: str) -> re.Pattern[str]:
    return re.compile(r"(?<![\w-])" + re.escape(term) + r"(?![\w-])", re.IGNORECASE)


def _target(root: Path, rel: PurePosixPath, prefix: str, area: str, rest: str):
    """Where a path reference points, relative to the root, or None if it
    stays inside the file's own folder tree or leaves the repository."""
    prefix = prefix.replace("\\", "/")
    rest = rest.replace("\\", "/")
    here = rel.parent
    if prefix.startswith("./") and ".." not in prefix:
        return None  # an explicit local folder
    if prefix:
        joined = os.path.normpath(os.path.join(str(here), prefix, area, rest))
        if joined.startswith(".."):
            return None
        return PurePosixPath(joined.replace(os.sep, "/"))
    # A bare `area/...`: a local folder of that name wins, otherwise it names
    # the root area.
    if (root / Path(str(here)) / area).is_dir() and here != PurePosixPath("."):
        return None
    return PurePosixPath(area, rest) if rest else PurePosixPath(area)


def _check_refs(root, rel, area, text, adapter_ids, role_ids, terms):
    breaches: list[Breach] = []
    own_adapter = _adapter_folder(rel)
    allowed = GOVERNED[area] | {area}
    if area in SAMPLES_AS_TEST_INPUT and _is_test(rel):
        allowed = allowed | {"samples"}
    lines = text.splitlines()
    for n, line in enumerate(lines, 1):
        for m in _PATH_REF.finditer(line):
            target = _target(root, rel, m.group(1), m.group(2), m.group(3))
            if target is None:
                continue
            t_area = target.parts[0]
            if t_area not in ALL_AREAS:
                continue
            ref = m.group(0)
            if t_area not in allowed:
                why = (
                    f"`{area}/` may read `samples/` only from its tests"
                    if t_area == "samples" and area in SAMPLES_AS_TEST_INPUT
                    else f"`{area}/` must never depend on `{t_area}/`"
                )
                breaches.append(Breach(str(rel), n, f"references `{ref}`; {why} ({ADR})"))
            elif area == "adapters" and t_area == "adapters":
                other = PurePosixPath(*target.parts[:3]) if len(target.parts) >= 3 else None
                if other is not None and own_adapter is not None and other != own_adapter:
                    breaches.append(
                        Breach(
                            str(rel),
                            n,
                            f"references `{ref}`; an adapter depends only on itself "
                            f"and `contracts/`, never on another adapter ({ADR})",
                        )
                    )
    if area == "adapters" and own_adapter is not None:
        for n, line in enumerate(lines, 1):
            for m in _REL_PATH.finditer(line):
                joined = os.path.normpath(
                    os.path.join(str(rel.parent), m.group(1).replace("\\", "/"), m.group(2).replace("\\", "/"))
                )
                target = PurePosixPath(joined.replace(os.sep, "/"))
                if (
                    len(target.parts) >= 3
                    and target.parts[0] == "adapters"
                    and PurePosixPath(*target.parts[:3]) != own_adapter
                    and m.group(2).split("/")[0].split("\\")[0] not in ALL_AREAS
                ):
                    breaches.append(
                        Breach(
                            str(rel),
                            n,
                            f"references `{m.group(0)}`; an adapter depends only on itself "
                            f"and `contracts/`, never on another adapter ({ADR})",
                        )
                    )
    if area == "core":
        for aid in sorted(adapter_ids):
            breaches += _find(
                rel,
                lines,
                aid,
                f"names adapter `{aid}`; the core finds adapters only through capability bindings, never by id ({ADR})",
            )
    if area in {"core", "workflows"}:
        for rid in sorted(role_ids):
            breaches += _find(
                rel, lines, rid, f"names role `{rid}`; `{area}/` binds to responsibilities, never to role ids ({ADR})"
            )
    if area in NO_SAMPLE_TERMS:
        for term in sorted(terms):
            breaches += _find(
                rel,
                lines,
                term,
                f"uses sample-domain term `{term}`; samples are test data only and never reach `{area}/` ({ADR})",
            )
    return breaches


def _find(rel, lines, needle, message):
    pattern = _word(needle)
    return [Breach(str(rel), n, message) for n, line in enumerate(lines, 1) if pattern.search(line)]


def _is_dotnet(rel: PurePosixPath) -> bool:
    name = rel.name.lower()
    return rel.suffix.lower() in DOTNET_SUFFIXES or name in DOTNET_NAMES


def _dotnet_allowed(rel: PurePosixPath) -> bool:
    area = _area(rel)
    return area == "core" or area in SUPPORT or _adapter_folder(rel) is not None


def check(root: Path) -> list[Breach]:
    root = root.resolve()
    adapter_ids, role_ids, terms = _ids(root)
    breaches: list[Breach] = []
    for path in _files(root):
        rel = _rel(root, path)
        if _is_dotnet(rel) and not _dotnet_allowed(rel):
            breaches.append(
                Breach(
                    str(rel),
                    0,
                    ".NET file outside `core/`; .NET stays in the core, or in an "
                    "adapter written in .NET (ADR 0001, rule 3; ADR 0008)",
                )
            )
        area = _area(rel)
        if area is None or area in SUPPORT or _is_area_readme(rel):
            continue
        text = _read(path)
        if text is None:
            continue
        breaches += _check_refs(root, rel, area, text, adapter_ids, role_ids, terms)
    return breaches


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument(
        "--root",
        type=Path,
        default=Path(__file__).resolve().parents[2],
        help="repository root (default: this script's repository)",
    )
    args = parser.parse_args(argv)
    if not args.root.is_dir():
        print(f"Not a folder: {args.root}", file=sys.stderr)
        return 2
    breaches = check(args.root)
    for b in breaches:
        print(b)
    if breaches:
        print(f"\n{len(breaches)} breach(es) of the dependency rule. See {ADR}.")
        return 1
    print("Dependency rule: no breaches.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
