# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Split the old ISSUES.md backlog into the lightweight layout (Change 0004).

One-off conversion. Reads the Feature / Requirement / Task / Test backlog in
ISSUES.md and writes:

  backlog/features/<ID>.md  one file per Feature: the Feature, its Requirements,
                            and each Requirement's Tests. This is the spec. It
                            is never loaded into GitHub.
  backlog/TASKS.md          the Tasks, grouped by Feature. Staging input for
                            load_github.py. Deleted once the load is done,
                            because GitHub then holds the Tasks (done on
                            14 December 2026). Re-running this script would
                            bring it back: delete it again afterwards.
  backlog/README.md         how the backlog works, and an index of Features.

It was run once, against ISSUES.md as it was at commit f12c3c4, before that
file was cut down to conventions only. To run it again:

  git show f12c3c4:ISSUES.md > old-issues.md
  python scripts/backlog/split_issues.py old-issues.md

Standard library only. Safe to re-run: it overwrites the files it writes.
"""

from __future__ import annotations

import re
import sys
from dataclasses import dataclass, field
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
FIELD_RE = re.compile(r"^- \*\*([^*]+):\*\* ?(.*)$")
FEATURE_RE = re.compile(r"^## (M\d+-\d+): (.+)$")
CHILD_RE = re.compile(r"^### (M\d+-\d+)\.([RTV])(\d+): (.+)$")
LINK_RE = re.compile(r"\]\(([^)\s]+)\)")


@dataclass
class Item:
    id: str
    title: str
    fields: dict[str, str] = field(default_factory=dict)
    body: str = ""


@dataclass
class Feature(Item):
    requirements: list[Item] = field(default_factory=list)
    tasks: list[Item] = field(default_factory=list)
    tests: list[Item] = field(default_factory=list)


def slug(text: str) -> str:
    """GitHub's heading anchor for a heading's text."""
    text = text.strip().lower()
    text = re.sub(r"[^\w\- ]", "", text)
    return text.replace(" ", "-")


def anchor(item: Item) -> str:
    return slug(f"{item.id}: {item.title}")


def relink(text: str, prefix: str) -> str:
    """Rewrite relative markdown links so they still work from a deeper folder."""

    def fix(m: re.Match) -> str:
        target = m.group(1)
        if re.match(r"^(https?:|mailto:|#|/)", target):
            return m.group(0)
        return f"]({prefix}{target})"

    return LINK_RE.sub(fix, text)


def parse_block(lines: list[str]) -> tuple[dict[str, str], str]:
    fields: dict[str, str] = {}
    i = 0
    while i < len(lines):
        m = FIELD_RE.match(lines[i])
        if not m:
            break
        fields[m.group(1).strip()] = m.group(2).strip()
        i += 1
    body = "\n".join(lines[i:]).strip()
    body = re.sub(r"\n*---\s*$", "", body).strip()
    return fields, body


def parse(path: Path) -> list[Feature]:
    lines = path.read_text(encoding="utf-8").splitlines()
    start = next(i for i, l in enumerate(lines) if FEATURE_RE.match(l))
    end = next(i for i, l in enumerate(lines) if l.startswith("## Deferred"))
    features: list[Feature] = []
    current: Item | None = None
    buf: list[str] = []

    def flush() -> None:
        if current is None:
            return
        current.fields, current.body = parse_block(buf)

    for line in lines[start:end]:
        fm, cm = FEATURE_RE.match(line), CHILD_RE.match(line)
        if fm or cm:
            flush()
            buf = []
            if fm:
                current = Feature(fm.group(1), fm.group(2).strip())
                features.append(current)
            else:
                fid, kind, num, title = cm.groups()
                feat = features[-1]
                if fid != feat.id:
                    raise ValueError(f"{fid}.{kind}{num} is under {feat.id}")
                current = Item(f"{fid}.{kind}{num}", title.strip())
                {"R": feat.requirements, "T": feat.tasks, "V": feat.tests}[kind].append(current)
        else:
            buf.append(line)
    flush()
    return features


def ids(value: str) -> list[str]:
    return re.findall(r"M\d+-\d+(?:\.[RTV]\d+)?", value or "")


def meta_line(parts: list[str]) -> str:
    return "*" + " · ".join(p for p in parts if p) + "*"


def write_feature(f: Feature, out: Path) -> None:
    pre = "../../"
    req_ids = {r.id for r in f.requirements}
    tests_by_req: dict[str, list[Item]] = {r.id: [] for r in f.requirements}
    also_by_req: dict[str, list[Item]] = {r.id: [] for r in f.requirements}
    for t in f.tests:
        verifies = [v for v in ids(t.fields.get("Verifies", "")) if v in req_ids]
        if not verifies:
            raise ValueError(f"{t.id} verifies none of {f.id}'s requirements")
        tests_by_req[verifies[0]].append(t)
        for v in verifies[1:]:
            also_by_req[v].append(t)

    o: list[str] = [f"# {f.id}: {f.title}"]
    for key in ("Milestone", "Labels", "Owning role", "Layer", "Depends on", "Context"):
        if key in f.fields:
            o.append(f"- **{key}:** {f.fields[key]}")
    o += ["", relink(f.body, pre), "", "Tasks are tracked as GitHub issues: sub-issues of this Feature's issue.", ""]
    o += ["## Requirements", ""]
    for r in f.requirements:
        o += [f"### {r.id}: {r.title}"]
        o += [meta_line([r.fields.get("Kind"), r.fields.get("Principle"),
                         f"Source: {r.fields['Source']}" if r.fields.get("Source") else ""]), ""]
        if r.body:
            o += [relink(r.body, pre), ""]
        tests, also = tests_by_req[r.id], also_by_req[r.id]
        if tests or also:
            o += ["**Tests**", ""]
            for t in tests:
                verifies = ", ".join(ids(t.fields.get("Verifies", "")))
                extras = [t.fields.get("Test level"), f"verifies {verifies}"]
                for key in ("Sample domains", "Technology profiles", "Runs in CI"):
                    if t.fields.get(key) and t.fields[key] != "Not applicable":
                        extras.append(f"{key.lower()}: {t.fields[key]}")
                if t.fields.get("Owning role"):
                    who = t.fields["Owning role"]
                    if t.fields.get("Responsibility"):
                        who += f" ({t.fields['Responsibility']})"
                    extras.append(f"by {who}")
                elif t.fields.get("Responsibility"):
                    extras.append(f"by {t.fields['Responsibility']}")
                o += [f"- **{t.id}: {t.title}** ({'; '.join(e for e in extras if e)})"]
                other = {k: v for k, v in t.fields.items()
                         if k not in {"Type", "Verifies", "Test level", "Sample domains",
                                      "Technology profiles", "Runs in CI", "Owning role", "Responsibility"}}
                body = t.body
                if other:
                    body = "\n".join(f"- **{k}:** {v}" for k, v in other.items()) + ("\n\n" + body if body else "")
                if body:
                    o += ["", "  " + relink(body, pre).replace("\n", "\n  ")]
                o += [""]
            for t in also:
                home = next(r2 for r2 in f.requirements if t in tests_by_req[r2.id])
                o += [f"- Also verified by **{t.id}**, written under [{home.id}](#{anchor(home)}).", ""]
    out.write_text("\n".join(o).rstrip() + "\n", encoding="utf-8")


def write_tasks(features: list[Feature], out: Path) -> None:
    o = [
        "# Tasks: load staging",
        "",
        "Input for `scripts/backlog/load_github.py` (Change 0004). Once the load is done,",
        "GitHub holds the Tasks and this file is deleted, so there is only ever one copy.",
        "Each `##` is a Feature (its spec is in `features/`) and each `###` is one of its Tasks.",
        "",
    ]
    for f in features:
        if not f.tasks:
            continue
        o += [f"## {f.id}: {f.title}", ""]
        for t in f.tasks:
            o += [f"### {t.id}: {t.title}"]
            for k, v in t.fields.items():
                if k != "Type":
                    o.append(f"- **{k}:** {v}")
            o += ["", relink(t.body, "../"), ""] if t.body else [""]
    out.write_text("\n".join(o).rstrip() + "\n", encoding="utf-8")


def iteration_no(milestone: str) -> int:
    m = re.match(r"Iteration (\d+)", milestone)
    return int(m.group(1)) if m else 99


SETUP = """## Loading into GitHub (once)

1. **Create the Project** (a few clicks, no API): your profile, **Projects**, **New project**, *Table*. Name it *Quorfee*.
2. **Turn on auto-add** so the loader never has to call the Projects API: in the Project, **⋯**, **Workflows**,
   **Auto-add to project**, repository `quorfee`, filter `is:issue label:feature,task`, then **Save and turn on**.
   Also check that **Item closed** (sets Status to Done) and **Pull request merged** are on.
3. **Dry run**, then load. The first run can be just the next few iterations; load the rest later with the same command.

   ```powershell
   python scripts/backlog/load_github.py --iterations 0-2
   python scripts/backlog/load_github.py --apply --iterations 0-2
   ```

   If issues from the earlier load still exist, the loader reuses Features and Tasks by their ID and
   re-parents the Tasks. Add `--close-superseded` to close the old Requirement and Test issues, each
   with a comment pointing to its spec file.
4. **Delete `backlog/TASKS.md`** once every Task is loaded, so GitHub is the only copy.

## Views (set up once in the Project)

| View | Layout | Settings |
|---|---|---|
| **Plan** | Table | Filter `label:task`, group by **Parent issue**, show Milestone, Status, Labels |
| **Iteration** | Board | Filter `label:task milestone:"Iteration 0 – Foundations"` (change per iteration), columns by Status |
| **Features** | Table | Filter `label:feature`, show **Sub-issues progress**, Milestone, group by Milestone |
| **Roadmap** | Roadmap | Filter `label:feature`, group by Milestone |

Slice any view from the filter bar, for example `label:role:architect`, `parent-issue:Quorfee/quorfee#12` or `-status:Done`.
""".splitlines()


def write_readme(features: list[Feature], out: Path) -> None:
    o = [
        "# Quorfee backlog",
        "",
        "How Quorfee's own work is planned and tracked ([Change 0004](../changes/0004-lightweight-backlog.md)).",
        "",
        "| What | Where | Status lives in |",
        "|---|---|---|",
        "| **Feature** | A GitHub issue labelled `feature`, plus its spec in [`features/`](features/) | GitHub (closed when all its Tasks are) |",
        "| **Task** | A GitHub issue labelled `task`, a sub-issue of its Feature | GitHub (closed when its pull request merges) |",
        "| **Iteration** | The issue's milestone | GitHub |",
        "| **Requirement** | A `###` section of the Feature's spec file | The repository, changed by pull request |",
        "| **Test** | A bullet under the Requirement it verifies | The repository; results go in the pull request |",
        "",
        "Each fact has one home, so nothing is synced. Only Features and Tasks are issues.",
        "",
        "## Features",
        "",
        "| Feature | Iteration | Depends on | Reqs | Tests | Tasks |",
        "|---|---|---|---|---|---|",
    ]
    for f in sorted(features, key=lambda f: (iteration_no(f.fields.get("Milestone", "")),)):
        it = iteration_no(f.fields.get("Milestone", ""))
        dep = f.fields.get("Depends on", "none")
        o.append(f"| [{f.id}: {f.title}](features/{f.id}.md) | {it} | {dep} | "
                 f"{len(f.requirements)} | {len(f.tests)} | {len(f.tasks)} |")
    o += ["", "Generated once by `scripts/backlog/split_issues.py`. Add a row by hand when a Feature is added.", ""]
    o += SETUP
    out.write_text("\n".join(o) + "\n", encoding="utf-8")


def main() -> None:
    src = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "ISSUES.md"
    features = parse(src)
    fdir = ROOT / "backlog" / "features"
    fdir.mkdir(parents=True, exist_ok=True)
    for f in features:
        write_feature(f, fdir / f"{f.id}.md")
    write_tasks(features, ROOT / "backlog" / "TASKS.md")
    write_readme(features, ROOT / "backlog" / "README.md")
    n = lambda attr: sum(len(getattr(f, attr)) for f in features)
    print(f"{len(features)} features, {n('requirements')} requirements, "
          f"{n('tests')} tests, {n('tasks')} tasks")
    print(f"GitHub issues after the change: {len(features) + n('tasks')} "
          f"(was {len(features) + n('requirements') + n('tests') + n('tasks')})")


if __name__ == "__main__":
    main()
