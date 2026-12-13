"""Load the lightweight backlog into GitHub issues (Change 0004).

Creates one issue per Feature and one per Task, makes each Task a sub-issue of
its Feature, and puts both in the Feature's milestone (the iteration).
Requirements and Tests are NOT issues: they stay in backlog/features/*.md.

Built to be gentle with GitHub's limits:
  * Dry run by default. Nothing is written without --apply.
  * One list call per 100 existing issues, so items already in GitHub (from
    this load or the old one) are reused, not duplicated.
  * Writes are paced (default 1.5 s apart) and retried after GitHub's own
    Retry-After / rate-limit reset when it says to slow down.
  * Progress is saved to backlog/.load-state.json, so a stopped run resumes.
  * No Project API calls. Turn on the Project's "Auto-add to project"
    workflow (filter: is:issue label:feature,task) before running, and GitHub
    adds the issues itself. --project-number is there only as a fallback.

Usage:
  python scripts/backlog/load_github.py                    # dry run, all iterations
  python scripts/backlog/load_github.py --iterations 0-2   # dry run, Tasks of Iterations 0-2 only
  python scripts/backlog/load_github.py --apply --iterations 0-2
  python scripts/backlog/load_github.py --apply --close-superseded   # also close old Requirement/Test issues

Token: GITHUB_TOKEN or GH_TOKEN, else `gh auth token`. It needs the repo scope
(classic) or Issues: read and write (fine-grained); plus project scope only
for --project-number.

Standard library only.
"""

from __future__ import annotations

import argparse
import json
import os
import posixpath
import re
import subprocess
import sys
import time
import urllib.error
import urllib.request
from dataclasses import dataclass, field
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BACKLOG = ROOT / "backlog"
STATE_FILE = BACKLOG / ".load-state.json"
API = "https://api.github.com"
FIELD_RE = re.compile(r"^- \*\*([^*]+):\*\* ?(.*)$")
ID_TITLE_RE = re.compile(r"^(M\d+-\d+(?:\.[RTV]\d+)?)\s*[:\-–]\s*")
LINK_RE = re.compile(r"\]\(([^)\s]+)\)")

ROLE_COLOUR = "c5def5"
TOPIC_COLOUR = "ededed"
TYPE_LABELS = {
    "feature": ("0e8a16", "A Quorfee Feature: the parent of its Tasks"),
    "task": ("1d76db", "A unit of work: a sub-issue of its Feature"),
}


# --------------------------------------------------------------------------- model


@dataclass
class Feature:
    id: str
    title: str
    fields: dict[str, str]
    summary: str
    requirements: dict[str, str]  # requirement id -> heading anchor
    tasks: list["Task"] = field(default_factory=list)

    @property
    def iteration(self) -> int:
        m = re.match(r"Iteration (\d+)", self.fields.get("Milestone", ""))
        return int(m.group(1)) if m else 99


@dataclass
class Task:
    id: str
    title: str
    fields: dict[str, str]
    body: str
    feature: Feature


def slug(text: str) -> str:
    text = text.strip().lower()
    text = re.sub(r"[^\w\- ]", "", text)
    return text.replace(" ", "-")


def split_fields(lines: list[str]) -> tuple[dict[str, str], list[str]]:
    fields: dict[str, str] = {}
    i = 0
    while i < len(lines) and (m := FIELD_RE.match(lines[i])):
        fields[m.group(1).strip()] = m.group(2).strip()
        i += 1
    return fields, lines[i:]


def read_features() -> dict[str, Feature]:
    features: dict[str, Feature] = {}
    for path in sorted((BACKLOG / "features").glob("*.md")):
        lines = path.read_text(encoding="utf-8").splitlines()
        m = re.match(r"^# (M\d+-\d+): (.+)$", lines[0])
        if not m:
            raise SystemExit(f"{path}: first line must be '# <ID>: <title>'")
        fields, rest = split_fields(lines[1:])
        summary: list[str] = []
        for line in rest:
            if line.startswith("## ") or line.startswith("Tasks are tracked as GitHub issues"):
                break
            summary.append(line)
        reqs = {}
        for line in rest:
            rm = re.match(r"^### (M\d+-\d+\.R\d+): (.+)$", line)
            if rm:
                reqs[rm.group(1)] = slug(f"{rm.group(1)}: {rm.group(2)}")
        features[m.group(1)] = Feature(m.group(1), m.group(2).strip(), fields, "\n".join(summary).strip(), reqs)
    return features


def read_tasks(features: dict[str, Feature]) -> None:
    path = BACKLOG / "TASKS.md"
    if not path.exists():
        return
    feature: Feature | None = None
    current: list[str] | None = None
    head: tuple[str, str] | None = None

    def flush() -> None:
        if head and current is not None and feature:
            fields, body = split_fields(current)
            feature.tasks.append(Task(head[0], head[1], fields, "\n".join(body).strip(), feature))

    for line in path.read_text(encoding="utf-8").splitlines():
        fm = re.match(r"^## (M\d+-\d+): ", line)
        tm = re.match(r"^### (M\d+-\d+\.T\d+): (.+)$", line)
        if fm:
            flush()
            head, current = None, None
            feature = features.get(fm.group(1))
            if feature is None:
                raise SystemExit(f"TASKS.md names {fm.group(1)}, which has no file in backlog/features/")
        elif tm:
            flush()
            head, current = (tm.group(1), tm.group(2).strip()), []
        elif current is not None:
            current.append(line)
    flush()


def ids(value: str) -> list[str]:
    return re.findall(r"M\d+-\d+(?:\.[RTV]\d+)?", value or "")


def labels_of(value: str) -> list[str]:
    return [l.strip() for l in (value or "").split(",") if l.strip()]


def topo_order(features: dict[str, Feature]) -> list[Feature]:
    """Features in an order where each comes after what it depends on, where possible."""
    done: list[Feature] = []
    seen: set[str] = set()

    def visit(f: Feature, stack: set[str]) -> None:
        if f.id in seen or f.id in stack:
            return
        stack.add(f.id)
        for d in ids(f.fields.get("Depends on", "")):
            if d in features:
                visit(features[d], stack)
        seen.add(f.id)
        done.append(f)

    for f in sorted(features.values(), key=lambda f: (f.iteration, f.id)):
        visit(f, set())
    return done


# --------------------------------------------------------------------------- GitHub


class GitHub:
    def __init__(self, repo: str, token: str | None, pace: float, apply: bool):
        self.repo, self.token, self.pace, self.apply = repo, token, pace, apply
        self.last_write = 0.0
        self.writes = 0

    def call(self, method: str, path: str, body: dict | None = None, ok: tuple[int, ...] = ()) -> tuple[int, object, dict]:
        url = path if path.startswith("http") else f"{API}{path}"
        write = method != "GET"
        if write:
            wait = self.pace - (time.monotonic() - self.last_write)
            if wait > 0:
                time.sleep(wait)
        for attempt in range(8):
            req = urllib.request.Request(url, method=method, data=json.dumps(body).encode() if body is not None else None)
            req.add_header("Accept", "application/vnd.github+json")
            req.add_header("X-GitHub-Api-Version", "2022-11-28")
            req.add_header("User-Agent", "quorfee-backlog-loader")
            if self.token:
                req.add_header("Authorization", f"Bearer {self.token}")
            try:
                with urllib.request.urlopen(req, timeout=60) as resp:
                    data = resp.read()
                    if write:
                        self.last_write = time.monotonic()
                        self.writes += 1
                    return resp.status, json.loads(data) if data else None, dict(resp.headers)
            except urllib.error.HTTPError as e:
                text = e.read().decode(errors="replace")
                if e.code in ok:
                    return e.code, text, dict(e.headers)
                limited = e.code == 429 or (e.code == 403 and "rate limit" in text.lower())
                if not limited:
                    raise SystemExit(f"{method} {path} failed: HTTP {e.code}\n{text}")
                delay = self._backoff(e.headers, attempt)
                print(f"  GitHub asked us to slow down; waiting {delay:.0f}s (attempt {attempt + 1}/8)")
                time.sleep(delay)
            except urllib.error.URLError as e:
                delay = 5 * 2 ** attempt
                print(f"  network error ({e.reason}); retrying in {delay}s")
                time.sleep(delay)
        raise SystemExit(f"{method} {path}: gave up after repeated rate limiting. Re-run later; progress is saved.")

    @staticmethod
    def _backoff(headers, attempt: int) -> float:
        if headers.get("Retry-After"):
            return float(headers["Retry-After"]) + 1
        if headers.get("X-RateLimit-Remaining") == "0" and headers.get("X-RateLimit-Reset"):
            return max(5.0, float(headers["X-RateLimit-Reset"]) - time.time() + 2)
        return 60.0 * 2 ** min(attempt, 3)

    def paged(self, path: str) -> list[dict]:
        items: list[dict] = []
        url: str | None = f"{API}{path}{'&' if '?' in path else '?'}per_page=100"
        while url:
            _, data, headers = self.call("GET", url)
            items += data  # type: ignore[operator]
            m = re.search(r'<([^>]+)>;\s*rel="next"', headers.get("Link", ""))
            url = m.group(1) if m else None
        return items


# --------------------------------------------------------------------------- bodies


def absolutise(text: str, base_dir: str, blob: str) -> str:
    def fix(m: re.Match) -> str:
        target = m.group(1)
        if re.match(r"^(https?:|mailto:|#)", target):
            return m.group(0)
        return f"]({blob}{posixpath.normpath(posixpath.join(base_dir, target))})"

    return LINK_RE.sub(fix, text)


def ref(id_: str, state: dict) -> str:
    n = state["issues"].get(id_, {}).get("number")
    return f"#{n} ({id_})" if n else id_


def feature_body(f: Feature, state: dict, blob: str) -> str:
    spec = f"{blob}backlog/features/{f.id}.md"
    deps = [ref(d, state) for d in ids(f.fields.get("Depends on", ""))]
    lines = [
        absolutise(f.summary, "backlog/features", blob),
        "",
        f"- **Spec (requirements and tests):** [backlog/features/{f.id}.md]({spec})",
        f"- **Depends on:** {', '.join(deps) if deps else 'none'}",
    ]
    for key in ("Owning role", "Layer", "Context"):
        if f.fields.get(key):
            lines.append(f"- **{key}:** {f.fields[key]}")
    lines += ["", f"Tasks are sub-issues of this issue. Close it when they are all closed. ([Change 0004]({blob}changes/0004-lightweight-backlog.md))"]
    return "\n".join(lines)


def task_body(t: Task, state: dict, blob: str) -> str:
    spec = f"{blob}backlog/features/{t.feature.id}.md"
    implements = []
    for r in ids(t.fields.get("Implements", "")):
        feat_id = r.split(".")[0]
        anchor = t.feature.requirements.get(r)
        implements.append(f"[{r}]({blob}backlog/features/{feat_id}.md#{anchor})" if anchor else r)
    lines = [
        f"- **Feature:** {ref(t.feature.id, state)}: {t.feature.title}",
        f"- **Implements:** {', '.join(implements) if implements else 'see the Feature spec'}",
    ]
    for key, value in t.fields.items():
        if key not in {"Implements", "Owning role"}:
            lines.append(f"- **{key}:** {value}")
    lines += ["", absolutise(t.body, "backlog", blob), "", f"Requirements and their tests: [{t.feature.id} spec]({spec})"]
    return "\n".join(lines).strip()


def feature_labels(f: Feature) -> list[str]:
    out = ["feature", *labels_of(f.fields.get("Labels", ""))]
    if f.fields.get("Owning role"):
        out.append(f"role:{f.fields['Owning role']}")
    return out


def task_labels(t: Task) -> list[str]:
    role = t.fields.get("Owning role") or t.feature.fields.get("Owning role")
    return ["task"] + ([f"role:{role}"] if role else [])


# --------------------------------------------------------------------------- run


def parse_iterations(spec: str | None) -> set[int] | None:
    if not spec:
        return None
    out: set[int] = set()
    for part in spec.split(","):
        a, _, b = part.partition("-")
        out.update(range(int(a), int(b or a) + 1))
    return out


def default_repo() -> str:
    try:
        url = subprocess.run(["git", "config", "--get", "remote.origin.url"], cwd=ROOT,
                             capture_output=True, text=True, check=True).stdout.strip()
    except (OSError, subprocess.CalledProcessError):
        return ""
    m = re.search(r"github\.com[:/]([^/]+/[^/.]+)", url)
    return m.group(1) if m else ""


def get_token() -> str | None:
    tok = os.environ.get("GITHUB_TOKEN") or os.environ.get("GH_TOKEN")
    if tok:
        return tok
    try:
        return subprocess.run(["gh", "auth", "token"], capture_output=True, text=True, check=True).stdout.strip() or None
    except (OSError, subprocess.CalledProcessError):
        return None


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--repo", default=default_repo(), help="owner/name (default: this clone's origin)")
    ap.add_argument("--apply", action="store_true", help="write to GitHub (default: dry run)")
    ap.add_argument("--iterations", help="load Tasks only for these iterations, e.g. 0-2 or 0,1 (Features are always loaded)")
    ap.add_argument("--update", action="store_true", help="also rewrite title, body, labels and milestone of issues that already exist")
    ap.add_argument("--close-superseded", action="store_true", help="close old Requirement/Test issues as not planned, pointing to the spec file")
    ap.add_argument("--dependencies", action="store_true", help="also record Feature 'Depends on' as GitHub blocked-by links (one call each)")
    ap.add_argument("--project-number", type=int, help="fallback: add each issue to this Project (prefer the auto-add workflow)")
    ap.add_argument("--pace", type=float, default=1.5, help="seconds between writes (default 1.5)")
    args = ap.parse_args()
    if not args.repo:
        raise SystemExit("Give --repo owner/name")

    features = read_features()
    read_tasks(features)
    wanted = parse_iterations(args.iterations)
    order = topo_order(features)
    tasks = [t for f in order for t in f.tasks if wanted is None or f.iteration in wanted]

    token = get_token()
    if args.apply and not token:
        raise SystemExit("No token: set GITHUB_TOKEN, or install the GitHub CLI and run `gh auth login`.")
    gh = GitHub(args.repo, token, args.pace, args.apply)
    owner, name = args.repo.split("/")
    blob = f"https://github.com/{args.repo}/blob/main/"
    mode = "APPLY" if args.apply else "DRY RUN"
    print(f"{mode}: {args.repo}: {len(order)} Features, {len(tasks)} Tasks"
          + (f" (iterations {sorted(wanted)})" if wanted else ""))

    state = json.loads(STATE_FILE.read_text()) if STATE_FILE.exists() else {"repo": args.repo, "issues": {}}
    if state.get("repo") != args.repo:
        raise SystemExit(f"{STATE_FILE} is for {state.get('repo')}; delete it to load into {args.repo}")

    # 1. What is already there (a few read calls).
    existing: dict[str, dict] = {}
    if token:
        for issue in gh.paged(f"/repos/{args.repo}/issues?state=all"):
            if "pull_request" in issue:
                continue
            m = ID_TITLE_RE.match(issue["title"])
            if m:
                existing.setdefault(m.group(1), issue)
        for id_, issue in existing.items():
            state["issues"].setdefault(id_, {"number": issue["number"], "id": issue["id"]})
        print(f"Found {len(existing)} existing backlog issues")
    else:
        print("No token: assuming the repository has no backlog issues yet")

    def save() -> None:
        if args.apply:
            STATE_FILE.write_text(json.dumps(state, indent=1))

    plan = {"labels": 0, "milestones": 0, "create": 0, "update": 0, "link": 0, "close": 0, "depend": 0, "project": 0}

    # 2. Labels and milestones.
    want_labels = {l for f in order for l in feature_labels(f)} | {l for t in tasks for l in task_labels(t)}
    have_labels = {l["name"].lower() for l in gh.paged(f"/repos/{args.repo}/labels")} if token else set()
    for label in sorted(want_labels):
        if label.lower() in have_labels:
            continue
        plan["labels"] += 1
        colour, desc = TYPE_LABELS.get(label, (ROLE_COLOUR if label.startswith("role:") else TOPIC_COLOUR, ""))
        if args.apply:
            gh.call("POST", f"/repos/{args.repo}/labels", {"name": label, "color": colour, "description": desc}, ok=(422,))

    milestones = {m["title"]: m["number"] for m in gh.paged(f"/repos/{args.repo}/milestones?state=all")} if token else {}
    for title in sorted({f.fields["Milestone"] for f in order if f.fields.get("Milestone")}, key=lambda s: int(re.search(r"\d+", s).group())):
        if title in milestones:
            continue
        plan["milestones"] += 1
        if args.apply:
            _, data, _ = gh.call("POST", f"/repos/{args.repo}/milestones", {"title": title})
            milestones[title] = data["number"]  # type: ignore[index]

    # 3. Issues.
    def upsert(id_: str, title: str, body_fn, labels: list[str], milestone: str | None) -> bool:
        """Create the issue if missing (or update with --update). Returns True if newly created."""
        payload = {"title": f"{id_}: {title}", "labels": labels}
        if milestone and milestone in milestones:
            payload["milestone"] = milestones[milestone]
        if id_ in state["issues"]:
            if args.update:
                plan["update"] += 1
                if args.apply:
                    payload["body"] = body_fn()
                    gh.call("PATCH", f"/repos/{args.repo}/issues/{state['issues'][id_]['number']}", payload)
            return False
        plan["create"] += 1
        if args.apply:
            payload["body"] = body_fn()
            _, data, _ = gh.call("POST", f"/repos/{args.repo}/issues", payload)
            state["issues"][id_] = {"number": data["number"], "id": data["id"]}  # type: ignore[index]
            save()
            print(f"  created #{data['number']} {id_}")  # type: ignore[index]
        return True

    for f in order:
        upsert(f.id, f.title, lambda f=f: feature_body(f, state, blob), feature_labels(f), f.fields.get("Milestone"))

    for t in tasks:
        created = upsert(t.id, t.title, lambda t=t: task_body(t, state, blob), task_labels(t), t.feature.fields.get("Milestone"))
        linked = state["issues"].get(t.id, {}).get("parent") == t.feature.id
        if created or args.update or not linked:
            plan["link"] += 1
            if args.apply:
                parent = state["issues"][t.feature.id]["number"]
                child = state["issues"][t.id]["id"]
                gh.call("POST", f"/repos/{args.repo}/issues/{parent}/sub_issues",
                        {"sub_issue_id": child, "replace_parent": True}, ok=(422,))
                state["issues"][t.id]["parent"] = t.feature.id
                save()

    if args.dependencies:
        for f in order:
            for d in ids(f.fields.get("Depends on", "")):
                key = f"{f.id}<{d}"
                if d not in features or key in state.setdefault("dependencies", []):
                    continue
                plan["depend"] += 1
                if args.apply:
                    gh.call("POST", f"/repos/{args.repo}/issues/{state['issues'][f.id]['number']}/dependencies/blocked_by",
                            {"issue_id": state["issues"][d]["id"]}, ok=(422,))
                    state["dependencies"].append(key)
                    save()

    # 4. Old Requirement and Test issues: their content now lives in the spec files.
    if args.close_superseded:
        for id_, issue in sorted(existing.items()):
            if not re.search(r"\.[RV]\d+$", id_) or issue["state"] == "closed":
                continue
            plan["close"] += 1
            if args.apply:
                spec = f"{blob}backlog/features/{id_.split('.')[0]}.md"
                gh.call("POST", f"/repos/{args.repo}/issues/{issue['number']}/comments",
                        {"body": f"Requirements and tests now live in the Feature's spec file: {spec} "
                                 f"([Change 0004]({blob}changes/0004-lightweight-backlog.md)). Closing this issue."})
                gh.call("PATCH", f"/repos/{args.repo}/issues/{issue['number']}",
                        {"state": "closed", "state_reason": "not_planned"})

    # 5. Fallback only: add to a Project by number.
    if args.project_number:
        query = "query($o:String!,$n:Int!){ user(login:$o){projectV2(number:$n){id}} organization(login:$o){projectV2(number:$n){id}} }"
        project_id = None
        if token:
            _, data, _ = gh.call("POST", f"{API}/graphql", {"query": query, "variables": {"o": owner, "n": args.project_number}})
            d = data.get("data") or {}  # type: ignore[union-attr]
            project_id = ((d.get("user") or {}).get("projectV2") or {}).get("id") or ((d.get("organization") or {}).get("projectV2") or {}).get("id")
        for id_ in [f.id for f in order] + [t.id for t in tasks]:
            entry = state["issues"].get(id_)
            if entry and entry.get("project") == args.project_number:
                continue
            plan["project"] += 1
            if args.apply and project_id and entry:
                node = gh.call("GET", f"/repos/{args.repo}/issues/{entry['number']}")[1]["node_id"]  # type: ignore[index]
                gh.call("POST", f"{API}/graphql", {"query": "mutation($p:ID!,$c:ID!){addProjectV2ItemById(input:{projectId:$p,contentId:$c}){item{id}}}",
                                                   "variables": {"p": project_id, "c": node}})
                entry["project"] = args.project_number
                save()

    save()
    total = sum(v for k, v in plan.items() if k != "update") + plan["update"]
    print("Plan:" if not args.apply else "Done:", ", ".join(f"{k} {v}" for k, v in plan.items() if v) or "nothing to do")
    if not args.apply:
        est = total * (args.pace + 0.5) / 60
        print(f"{total} writes, about {est:.0f} minutes at --pace {args.pace}. Re-run with --apply to do it.")
    else:
        print(f"{gh.writes} writes made.")


if __name__ == "__main__":
    sys.exit(main())
