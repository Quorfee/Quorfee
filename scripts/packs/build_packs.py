# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Generate every AI tool instruction pack from the one source (M1-03.T1; the contract is
contracts/capabilities/ai-tool/).

The source is contracts/capabilities/ai-tool/instructions.md. Each folder under adapters/ai-tool/ is one
platform's adapter, and its `pack/` folder holds its templates, each at the path the platform reads it from.
Every template is copied into <out>/<platform>/ at the same path, with the placeholder {{quorfee:instructions}}
replaced by the source. Nothing is generated, and every problem is named, when:

  - the source isn't UTF-8 with LF line endings, or doesn't start with its title and then the two rules;
  - an adapter's folder name isn't a valid id, or it has no `pack/` folder, or no template in it;
  - a template is a link, isn't UTF-8, or has a CR line ending;
  - no template of an adapter holds the placeholder, or one holds it more than once;
  - anything but front matter and whitespace comes before the placeholder.

Run:   python scripts/packs/build_packs.py --out dist/ai-tool [--root .]
Tests: python -m unittest scripts/packs/test_build_packs.py
Exit:  0 generated, 1 refused, 2 the arguments or the output folder aren't usable.

Standard library only.
"""

from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

SOURCE = Path("contracts/capabilities/ai-tool/instructions.md")
ADAPTERS = Path("adapters/ai-tool")
PACK = "pack"
PLACEHOLDER = "{{quorfee:instructions}}"
RULES = ("Examples are not specifications.", "Requirements stay free of technology.")
ID = re.compile(r"^[a-z](?:[a-z0-9]|-(?=[a-z0-9]))*$")


class Refused(Exception):
    def __init__(self, problems: list[str]):
        super().__init__("\n".join(problems))
        self.problems = problems


def split_front_matter(text: str) -> tuple[str, str]:
    """(front matter, the rest). Front matter opens with a `---` line on the first line and closes with the
    next `---` line; without both, there is none."""
    if not text.startswith("---\n"):
        return "", text
    end = text.find("\n---\n", 3)
    if end == -1:
        if text.endswith("\n---"):
            return text, ""
        return "", text
    return text[: end + 5], text[end + 5 :]


def starts_with_rules(text: str) -> bool:
    """True when, after any front matter, the text is a title and then the two rules, as its first two list
    items (M1-03.R3)."""
    _, body = split_front_matter(text)
    lines = [line for line in body.split("\n") if line.strip()]
    if len(lines) < 3 or not lines[0].startswith("# "):
        return False
    return all(lines[i + 1].startswith(f"{i + 1}. **{rule}**") for i, rule in enumerate(RULES))


def _text(path: Path, label: str, problems: list[str]) -> str | None:
    if path.is_symlink():
        problems.append(f"{label} is a link")
        return None
    try:
        text = path.read_bytes().decode("utf-8")
    except UnicodeDecodeError:
        problems.append(f"{label} isn't UTF-8")
        return None
    if "\r" in text:
        problems.append(f"{label} has a CR line ending")
        return None
    return text


def fill(template: str, source: str) -> str:
    """The template with its placeholder replaced by the source, as the contract says."""
    alone = re.search(r"(?m)^" + re.escape(PLACEHOLDER) + r"$\n?", template)
    if alone:
        return template[: alone.start()] + source + template[alone.end() :]
    return template.replace(PLACEHOLDER, source.removesuffix("\n"))


def _template_problems(text: str, label: str) -> list[str]:
    count = text.count(PLACEHOLDER)
    if count > 1:
        return [f"{label} holds the placeholder {count} times, not once"]
    if count == 1:
        _, body = split_front_matter(text)
        before = body.split(PLACEHOLDER, 1)[0] if PLACEHOLDER in body else None
        if before is None:
            return [f"{label} has the placeholder inside its front matter"]
        if before.strip():
            return [f"{label} has something other than front matter before the placeholder"]
    return []


def plan(root: Path) -> tuple[str, dict[str, dict[str, str]]]:
    """Read and check the source and every adapter: (source, {platform: {path: template}}). Raises Refused."""
    problems: list[str] = []
    source = _text(root / SOURCE, SOURCE.as_posix(), problems)
    if source is not None and not starts_with_rules(source):
        problems.append(f"{SOURCE.as_posix()} doesn't start with its title and then the two rules: {' '.join(RULES)}")

    platforms: dict[str, dict[str, str]] = {}
    base = root / ADAPTERS
    folders = sorted(p for p in base.iterdir() if p.is_dir() and not p.name.startswith(".")) if base.is_dir() else []
    if not folders:
        problems.append(f"{ADAPTERS.as_posix()} has no adapter")
    for folder in folders:
        label = f"{ADAPTERS.as_posix()}/{folder.name}"
        if not ID.match(folder.name):
            problems.append(
                f"{label}: '{folder.name}' isn't a valid id (lower case letters, digits and single hyphens)"
            )
            continue
        pack = folder / PACK
        if not pack.is_dir():
            problems.append(f"{label} has no {PACK}/ folder")
            continue
        templates: dict[str, str] = {}
        for path in sorted(pack.rglob("*")):
            if path.is_dir() and not path.is_symlink():
                continue
            rel = path.relative_to(pack).as_posix()
            text = _text(path, f"{label}/{PACK}/{rel}", problems)
            if text is None:
                continue
            problems.extend(_template_problems(text, f"{label}/{PACK}/{rel}"))
            templates[rel] = text
        if not templates and not any(p.startswith(f"{label}/") for p in problems):
            problems.append(f"{label}/{PACK}/ has no template")
        elif templates and not any(PLACEHOLDER in t for t in templates.values()):
            problems.append(f"{label}: no template holds the placeholder {PLACEHOLDER}")
        platforms[folder.name] = templates

    if problems:
        raise Refused(problems)
    return source, platforms


def build(root: Path, out: Path) -> dict[str, list[str]]:
    """Generate every pack into out/<platform>/. Returns {platform: [paths]}. Raises Refused, writing nothing."""
    source, platforms = plan(root)
    packs = {name: {rel: fill(t, source) for rel, t in templates.items()} for name, templates in platforms.items()}
    problems = [
        f"the {name} pack's {rel} doesn't start with the two rules"
        for name, files in packs.items()
        for rel, text in files.items()
        if PLACEHOLDER in platforms[name][rel] and not starts_with_rules(text)
    ]
    if problems:
        raise Refused(problems)
    for name, files in packs.items():
        for rel, text in files.items():
            target = out / name / rel
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(text.encode("utf-8"))
    return {name: sorted(files) for name, files in packs.items()}


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Generate every AI tool instruction pack from the one source.")
    parser.add_argument("--out", required=True, type=Path, help="an empty or new folder to generate into")
    parser.add_argument("--root", default=Path(__file__).resolve().parents[2], type=Path, help="the repository root")
    args = parser.parse_args(argv)

    if not args.root.is_dir():
        print(f"{args.root} isn't a folder.", file=sys.stderr)
        return 2
    if args.out.exists() and (not args.out.is_dir() or any(args.out.iterdir())):
        print(f"{args.out} must be a new or empty folder.", file=sys.stderr)
        return 2

    try:
        packs = build(args.root.resolve(), args.out)
    except Refused as refused:
        for problem in refused.problems:
            print(f"REFUSED {problem}")
        print(f"\n{len(refused.problems)} problem(s). Nothing was generated.")
        return 1
    for name, paths in packs.items():
        print(f"Generated {name}: {', '.join(paths)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
