# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Load the lightweight backlog into GitHub issues (Change 0004).

Creates one issue per Feature and one per Task, makes each Task a sub-issue of
its Feature, and puts both in the Feature's milestone (the iteration).
Requirements and Tests are NOT issues: they stay in backlog/features/*.md.

Built to be gentle with GitHub's limits, and safe to stop and run again:
  * Dry run by default. Nothing is written without --apply.
  * Writes stay inside a budget below GitHub's secondary limits (at least 1 s
    apart, at most 60 a minute and 400 an hour; GitHub allows 80 and 500).
    When the hour's budget is used, it pauses; you can stop and re-run later.
  * When GitHub says to slow down (403/429), it waits as long as GitHub asks
    (Retry-After, or the rate-limit reset), else a minute, backing off.
    It also stops short of the primary limit by waiting for the reset.
  * Idempotent: one list call per 100 existing issues, so items already in
    GitHub (from this load or an earlier one) are reused by ID, never
    duplicated. If a create times out or gets a 5xx, it looks for the issue
    before trying again. IDs with more than one issue are reported.
  * Resumable: progress (issue numbers, sub-issue links, closes, and the last
    hour's write times) is saved to backlog/.load-state.json after every
    write, and checked against GitHub at the start of each run. Ctrl-C or a
    failure leaves nothing to roll back: run the same command again.
  * A lock file stops two loads running at once.
  * No Project API calls. Turn on the Project's "Auto-add to project"
    workflow (filter: is:issue label:feature,task) before running, and GitHub
    adds the issues itself. --project-number is there only as a fallback.
  * Tasks come from backlog/TASKS.md, which was deleted once they were loaded
    (13 December 2026). Without it, only Features are loaded or checked, and
    existing Task issues are left as they are.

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
import http.client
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
# Staging input for the Tasks. Deleted after the load of 13 December 2026, so
# GitHub is the only copy of the Tasks; without it only Features are loaded.
TASKS_FILE = BACKLOG / "TASKS.md"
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


def read_tasks(features: dict[str, Feature]) -> bool:
    """Add the Tasks in TASKS_FILE to their Features. False if the file is gone."""
    path = TASKS_FILE
    if not path.exists():
        return False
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
    return True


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

MAX_ATTEMPTS = 8


class GiveUp(Exception):
    """GitHub kept refusing or failing. Progress is saved; re-run later to resume."""


class ApiError(Exception):
    """GitHub rejected a request for a reason that retrying will not fix."""


class WriteBudget:
    """Paces content-creating requests (anything but GET) under GitHub's secondary limits.

    GitHub allows at most 80 content-creating requests a minute and 500 an hour, and
    asks for at least a second between them. The defaults stay below that to leave
    room for anything else using the same token. Write times are kept in the state
    file, so a run resumed after a stop still counts the writes of the last hour.
    """

    def __init__(self, history: list[float], pace: float, per_minute: int, per_hour: int):
        self.history, self.pace, self.per_minute, self.per_hour = history, pace, per_minute, per_hour

    def wait(self) -> None:
        while True:
            now = time.time()
            self.history[:] = [t for t in self.history if now - t < 3600]
            waits = [0.0]
            if self.history:
                waits.append(self.pace - (now - self.history[-1]))
            minute = [t for t in self.history if now - t < 60]
            if len(minute) >= self.per_minute:
                waits.append(60 - (now - minute[-self.per_minute]) + 0.5)
            if len(self.history) >= self.per_hour:
                waits.append(3600 - (now - self.history[-self.per_hour]) + 0.5)
            wait = max(waits)
            if wait <= 0:
                return
            if wait > 30:
                until = time.strftime("%H:%M", time.localtime(now + wait))
                print(f"  write budget used ({self.per_hour}/hour, {self.per_minute}/minute); pausing until about {until}."
                      " You can stop now and re-run later instead.")
            time.sleep(wait)

    def record(self) -> None:
        self.history.append(time.time())


def is_rate_limited(code: int, text: str, headers: dict[str, str]) -> bool:
    if code == 429:
        return True
    lowered = text.lower()
    return code == 403 and ("rate limit" in lowered or "abuse" in lowered or headers.get("x-ratelimit-remaining") == "0")


def backoff(headers: dict[str, str], attempt: int) -> float:
    """How long GitHub wants us to wait (headers are lower-cased)."""
    if headers.get("retry-after"):
        return float(headers["retry-after"]) + 1
    if headers.get("x-ratelimit-remaining") == "0" and headers.get("x-ratelimit-reset"):
        return max(5.0, float(headers["x-ratelimit-reset"]) - time.time() + 2)
    return 60.0 * 2 ** min(attempt, 4)  # GitHub: at least a minute, then back off


class GitHub:
    def __init__(self, repo: str, token: str | None, budget: WriteBudget, low_water: int = 50):
        self.repo, self.token, self.budget, self.low_water = repo, token, budget, low_water
        self.writes = 0

    def _send(self, method: str, url: str, body: dict | None) -> tuple[int, object, dict[str, str]]:
        # Only ever call GitHub's API: a pagination link from a response must not
        # send the token anywhere else, or open a non-HTTPS URL.
        if not url.startswith(f"{API}/"):
            raise ValueError(f"Refusing to call a URL outside {API}: {url}")
        req = urllib.request.Request(url, method=method, data=json.dumps(body).encode() if body is not None else None)
        req.add_header("Accept", "application/vnd.github+json")
        req.add_header("X-GitHub-Api-Version", "2022-11-28")
        req.add_header("User-Agent", "quorfee-backlog-loader")
        if body is not None:
            req.add_header("Content-Type", "application/json")
        if self.token:
            req.add_header("Authorization", f"Bearer {self.token}")
        # The URL is checked above.
        with urllib.request.urlopen(req, timeout=60) as resp:  # nosemgrep: python.lang.security.audit.dynamic-urllib-use-detected
            data = resp.read()
            # Header names differ in case between GitHub and proxies: compare lower-cased.
            return resp.status, json.loads(data) if data else None, {k.lower(): v for k, v in resp.headers.items()}

    def _mind_primary_limit(self, headers: dict[str, str]) -> None:
        """Stop short of the hourly primary limit instead of running into it."""
        remaining, reset = headers.get("x-ratelimit-remaining"), headers.get("x-ratelimit-reset")
        if remaining and reset and remaining.isdigit() and int(remaining) < self.low_water:
            wait = float(reset) - time.time() + 2
            if wait > 0:
                print(f"  only {remaining} API calls left this hour; waiting {wait:.0f}s for the limit to reset")
                time.sleep(wait)

    def call(self, method: str, path: str, body: dict | None = None, ok: tuple[int, ...] = (),
             recover=None) -> tuple[int, object, dict[str, str]]:
        """Make one API call, waiting and retrying as GitHub asks.

        `ok` lists status codes the caller handles itself. `recover` is for writes that
        are not safe to repeat (creating an issue or a comment): when a write's outcome
        is unknown (timeout, dropped connection, 5xx), it is called to look for the
        result before trying again, and whatever it finds is returned instead.
        """
        url = path if path.startswith("http") else f"{API}{path}"
        write = method != "GET"
        for attempt in range(MAX_ATTEMPTS):
            if write:
                self.budget.wait()
                self.budget.record()
            try:
                status, data, headers = self._send(method, url, body)
                if write:
                    self.writes += 1
                if isinstance(data, dict) and data.get("errors") and "graphql" in url:
                    if any(e.get("type") == "RATE_LIMITED" for e in data["errors"]):
                        delay = backoff(headers, attempt)
                        print(f"  GraphQL rate limited; waiting {delay:.0f}s (attempt {attempt + 1}/{MAX_ATTEMPTS})")
                        time.sleep(delay)
                        continue
                    raise ApiError(f"GraphQL errors: {data['errors']}")
                self._mind_primary_limit(headers)
                return status, data, headers
            except urllib.error.HTTPError as e:
                text = e.read().decode(errors="replace")
                headers = {k.lower(): v for k, v in (e.headers or {}).items()}
                if e.code in ok:
                    return e.code, text, headers
                if is_rate_limited(e.code, text, headers):
                    delay = backoff(headers, attempt)
                    print(f"  GitHub asked us to slow down; waiting {delay:.0f}s (attempt {attempt + 1}/{MAX_ATTEMPTS})")
                    time.sleep(delay)
                    continue  # a refused request was not carried out: safe to repeat
                if e.code < 500:
                    raise ApiError(f"{method} {path} failed: HTTP {e.code}\n{text}")
                problem = f"HTTP {e.code}"
            except (urllib.error.URLError, TimeoutError, ConnectionError, http.client.HTTPException) as e:
                problem = str(getattr(e, "reason", e)) or type(e).__name__
            delay = min(5 * 2 ** attempt, 120)
            print(f"  {method} {path}: {problem}; retrying in {delay}s (attempt {attempt + 1}/{MAX_ATTEMPTS})")
            time.sleep(delay)
            if write and recover is not None:
                found = recover()
                if found is not None:
                    print("  the earlier attempt had gone through; not repeating it")
                    return 200, found, {}
        raise GiveUp(f"{method} {path}: gave up after {MAX_ATTEMPTS} attempts.")

    def paged(self, path: str) -> list[dict]:
        items: list[dict] = []
        url: str | None = f"{API}{path}{'&' if '?' in path else '?'}per_page=100"
        while url:
            _, data, headers = self.call("GET", url)
            items += data  # type: ignore[operator]
            m = re.search(r'<([^>]+)>;\s*rel="next"', headers.get("link", ""))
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


def estimate_minutes(writes: int, args: argparse.Namespace, history: list[float]) -> float:
    """Simulate the write budget to say how long the writes will take."""
    clock = time.time()
    sim = [t for t in history if clock - t < 3600]
    start = clock
    for _ in range(writes):
        while True:
            sim[:] = [t for t in sim if clock - t < 3600]
            waits = [0.0] + ([args.pace - (clock - sim[-1])] if sim else [])
            minute = [t for t in sim if clock - t < 60]
            if len(minute) >= args.per_minute:
                waits.append(60 - (clock - minute[-args.per_minute]) + 0.5)
            if len(sim) >= args.per_hour:
                waits.append(3600 - (clock - sim[-args.per_hour]) + 0.5)
            if max(waits) <= 0:
                break
            clock += max(waits)
        sim.append(clock)
        clock += 0.5  # time for the request itself
    return (clock - start) / 60


def load_state(path: Path, repo: str) -> dict:
    state = json.loads(path.read_text(encoding="utf-8")) if path.exists() else {"repo": repo}
    if state.get("repo") != repo:
        raise SystemExit(f"{path} is for {state.get('repo')}; delete it to load into {repo}")
    for key, empty in (("issues", {}), ("writes", []), ("dependencies", []), ("commented", []), ("closed", [])):
        state.setdefault(key, empty)
    return state


def norm(text: str | None) -> str:
    return (text or "").replace("\r\n", "\n").strip()


def run(args: argparse.Namespace) -> int:
    features = read_features()
    if not read_tasks(features):
        print("backlog/TASKS.md is not here: the Tasks were loaded and now live only in GitHub. "
              "Only Features are checked; add a new Task as an issue by hand (ISSUES.md).")
    wanted = parse_iterations(args.iterations)
    order = topo_order(features)
    tasks = [t for f in order for t in f.tasks if wanted is None or f.iteration in wanted]
    task_ids = {t.id for t in tasks}
    repo = args.repo

    token = get_token()
    if args.apply and not token:
        raise SystemExit("No token: set GITHUB_TOKEN, or install the GitHub CLI and run `gh auth login`.")
    state_path = Path(args.state)
    state = load_state(state_path, repo)

    def save() -> None:
        if args.apply:
            tmp = state_path.with_suffix(".tmp")
            tmp.write_text(json.dumps(state, indent=1), encoding="utf-8")
            os.replace(tmp, state_path)  # never leave a half-written state file

    budget = WriteBudget(state["writes"], args.pace, args.per_minute, args.per_hour)
    record = budget.record
    budget.record = lambda: (record(), save())  # type: ignore[method-assign]
    gh = GitHub(repo, token, budget)
    blob = f"https://github.com/{repo}/blob/main/"
    print(f"{'APPLY' if args.apply else 'DRY RUN'}: {repo}: {len(order)} Features, {len(tasks)} Tasks"
          + (f" (iterations {sorted(wanted)})" if wanted else ""))

    # 1. What is already there (read calls only), and make the saved progress agree with it.
    existing: dict[str, dict] = {}
    duplicates: dict[str, list[int]] = {}
    if token:
        by_id: dict[str, list[dict]] = {}
        for issue in gh.paged(f"/repos/{repo}/issues?state=all"):
            m = None if "pull_request" in issue else ID_TITLE_RE.match(issue["title"])
            if m:
                by_id.setdefault(m.group(1), []).append(issue)
        for id_, found in by_id.items():
            saved = state["issues"].get(id_, {}).get("number")
            # Prefer the issue we already track, then an open one, then the oldest.
            found.sort(key=lambda i: (i["number"] != saved, i["state"] != "open", i["number"]))
            existing[id_] = found[0]
            if len(found) > 1:
                duplicates[id_] = [i["number"] for i in found]
        for id_, entry in list(state["issues"].items()):
            if id_ in existing and existing[id_]["number"] == entry["number"]:
                continue
            if id_ not in existing:
                # Not in the list yet (it can lag just after a create): ask for the issue itself.
                code, issue, _ = gh.call("GET", f"/repos/{repo}/issues/{entry['number']}", ok=(404, 410))
                if code == 200 and isinstance(issue, dict) and ID_TITLE_RE.match(issue["title"] or "") \
                        and ID_TITLE_RE.match(issue["title"]).group(1) == id_:
                    existing[id_] = issue
                    continue
            print(f"  {id_}: saved progress points to #{entry['number']}, which is no longer there; forgetting it")
            del state["issues"][id_]
        for id_, issue in existing.items():
            entry = state["issues"].setdefault(id_, {"number": issue["number"], "id": issue["id"]})
            entry.update(number=issue["number"], id=issue["id"])
        print(f"Found {len(existing)} existing backlog issues")
        if duplicates:
            print(f"Warning: {len(duplicates)} IDs have more than one issue. The first is used; close the others by hand:")
            for id_, numbers in sorted(duplicates.items()):
                print(f"  {id_}: " + ", ".join(f"#{n}" for n in numbers))
    else:
        print("No token: assuming the repository has no backlog issues yet")

    # Which Tasks are already sub-issues of their Feature (one read per Feature).
    if token:
        for f in order:
            pending = [t for t in f.tasks if t.id in task_ids and t.id in state["issues"]
                       and state["issues"][t.id].get("parent") != f.id]
            if pending and f.id in state["issues"]:
                children = {c["id"] for c in gh.paged(f"/repos/{repo}/issues/{state['issues'][f.id]['number']}/sub_issues")}
                for t in pending:
                    if state["issues"][t.id]["id"] in children:
                        state["issues"][t.id]["parent"] = f.id
    save()

    plan = {"labels": 0, "milestones": 0, "create": 0, "update": 0, "link": 0, "close": 0, "depend": 0, "project": 0}

    # 2. Labels and milestones.
    want_labels = {l for f in order for l in feature_labels(f)} | {l for t in tasks for l in task_labels(t)}
    have_labels = {l["name"].lower() for l in gh.paged(f"/repos/{repo}/labels")} if token else set()
    for label in sorted(want_labels):
        if label.lower() in have_labels:
            continue
        plan["labels"] += 1
        colour, desc = TYPE_LABELS.get(label, (ROLE_COLOUR if label.startswith("role:") else TOPIC_COLOUR, ""))
        if args.apply:
            gh.call("POST", f"/repos/{repo}/labels", {"name": label, "color": colour, "description": desc}, ok=(422,))

    def list_milestones() -> dict[str, int]:
        return {m["title"]: m["number"] for m in gh.paged(f"/repos/{repo}/milestones?state=all")} if token else {}

    def recover_milestone(title: str):
        number = list_milestones().get(title)
        return {"number": number} if number else None

    milestones = list_milestones()
    for title in sorted({f.fields["Milestone"] for f in order if f.fields.get("Milestone")}, key=lambda s: int(re.search(r"\d+", s).group())):
        if title in milestones:
            continue
        plan["milestones"] += 1
        if args.apply:
            code, data, _ = gh.call("POST", f"/repos/{repo}/milestones", {"title": title}, ok=(422,),
                                    recover=lambda title=title: recover_milestone(title))
            if code == 422:  # already exists (an earlier attempt went through)
                milestones = list_milestones()
                if title not in milestones:
                    raise ApiError(f"Could not create milestone {title!r}: {data}")
            else:
                milestones[title] = data["number"]  # type: ignore[index]

    # 3. Issues.
    def find_created(title: str):
        for issue in gh.call("GET", f"/repos/{repo}/issues?state=all&sort=created&direction=desc&per_page=100")[1]:  # type: ignore[union-attr]
            if issue["title"] == title and "pull_request" not in issue:
                return issue
        return None

    def upsert(id_: str, title: str, body_fn, labels: list[str], milestone: str | None) -> bool:
        """Create the issue if missing (or bring it up to date with --update). Returns True if newly created."""
        payload: dict = {"title": f"{id_}: {title}", "labels": labels}
        if milestone and milestone in milestones:
            payload["milestone"] = milestones[milestone]
        if id_ in state["issues"]:
            if args.update:
                payload["body"] = body_fn()
                have = existing.get(id_)
                if have and (norm(have.get("title")) == payload["title"] and norm(have.get("body")) == norm(payload["body"])
                             and {l["name"] for l in have.get("labels", [])} == set(labels)
                             and (have.get("milestone") or {}).get("number") == payload.get("milestone")):
                    return False  # already up to date: nothing to write
                plan["update"] += 1
                if args.apply:
                    gh.call("PATCH", f"/repos/{repo}/issues/{state['issues'][id_]['number']}", payload)
            return False
        plan["create"] += 1
        if args.apply:
            payload["body"] = body_fn()
            _, data, _ = gh.call("POST", f"/repos/{repo}/issues", payload, recover=lambda: find_created(payload["title"]))
            state["issues"][id_] = {"number": data["number"], "id": data["id"]}  # type: ignore[index]
            save()
            print(f"  created #{data['number']} {id_}")  # type: ignore[index]
        return True

    for f in order:
        upsert(f.id, f.title, lambda f=f: feature_body(f, state, blob), feature_labels(f), f.fields.get("Milestone"))

    for t in tasks:
        upsert(t.id, t.title, lambda t=t: task_body(t, state, blob), task_labels(t), t.feature.fields.get("Milestone"))
        if state["issues"].get(t.id, {}).get("parent") == t.feature.id:
            continue
        plan["link"] += 1
        if args.apply:
            parent = state["issues"][t.feature.id]["number"]
            child = state["issues"][t.id]["id"]
            code, text, _ = gh.call("POST", f"/repos/{repo}/issues/{parent}/sub_issues",
                                    {"sub_issue_id": child, "replace_parent": True}, ok=(422,))
            if code == 422:  # fine if it is already linked; check rather than assume
                if child not in {c["id"] for c in gh.paged(f"/repos/{repo}/issues/{parent}/sub_issues")}:
                    raise ApiError(f"Could not make {t.id} a sub-issue of #{parent}: {text}")
            state["issues"][t.id]["parent"] = t.feature.id
            save()

    if args.dependencies:
        for f in order:
            for d in ids(f.fields.get("Depends on", "")):
                key = f"{f.id}<{d}"
                if d not in features or key in state["dependencies"]:
                    continue
                plan["depend"] += 1
                if args.apply:
                    gh.call("POST", f"/repos/{repo}/issues/{state['issues'][f.id]['number']}/dependencies/blocked_by",
                            {"issue_id": state["issues"][d]["id"]}, ok=(422,))
                    state["dependencies"].append(key)
                    save()

    # 4. Old Requirement and Test issues: their content now lives in the spec files.
    if args.close_superseded:
        for id_, issue in sorted(existing.items()):
            if not re.search(r"\.[RV]\d+$", id_) or issue["state"] == "closed" or id_ in state["closed"]:
                continue
            plan["close"] += 1
            if args.apply:
                number = issue["number"]
                spec = f"{blob}backlog/features/{id_.split('.')[0]}.md"
                comment = (f"Requirements and tests now live in the Feature's spec file: {spec} "
                           f"([Change 0004]({blob}changes/0004-lightweight-backlog.md)). Closing this issue.")
                if id_ not in state["commented"]:
                    gh.call("POST", f"/repos/{repo}/issues/{number}/comments", {"body": comment},
                            recover=lambda number=number, comment=comment: next(
                                (c for c in gh.paged(f"/repos/{repo}/issues/{number}/comments") if norm(c["body"]) == norm(comment)), None))
                    state["commented"].append(id_)
                    save()
                gh.call("PATCH", f"/repos/{repo}/issues/{number}", {"state": "closed", "state_reason": "not_planned"})
                state["closed"].append(id_)
                save()

    # 5. Fallback only: add to a Project by number.
    if args.project_number:
        owner = repo.split("/")[0]
        project_id = None
        if token:
            for kind in ("user", "organization"):
                query = f"query($o:String!,$n:Int!){{ {kind}(login:$o){{projectV2(number:$n){{id}}}} }}"
                try:  # GraphQL answers with an error when the owner is not of this kind
                    _, data, _ = gh.call("POST", f"{API}/graphql", {"query": query, "variables": {"o": owner, "n": args.project_number}})
                except ApiError:
                    continue
                project_id = gh_project_id(data, kind)
                if project_id:
                    break
            if not project_id:
                raise ApiError(f"No Project number {args.project_number} found for {owner}")
        for id_ in [f.id for f in order] + [t.id for t in tasks]:
            entry = state["issues"].get(id_)
            if entry and entry.get("project") == args.project_number:
                continue
            plan["project"] += 1
            if args.apply and project_id and entry:
                node = gh.call("GET", f"/repos/{repo}/issues/{entry['number']}")[1]["node_id"]  # type: ignore[index]
                gh.call("POST", f"{API}/graphql", {"query": "mutation($p:ID!,$c:ID!){addProjectV2ItemById(input:{projectId:$p,contentId:$c}){item{id}}}",
                                                   "variables": {"p": project_id, "c": node}})
                entry["project"] = args.project_number
                save()

    save()
    total = sum(plan.values())
    print(("Done:" if args.apply else "Plan:"), ", ".join(f"{k} {v}" for k, v in plan.items() if v) or "nothing to do")
    if args.apply:
        print(f"{gh.writes} writes made.")
    else:
        print(f"{total} writes, about {estimate_minutes(total, args, state['writes']):.0f} minutes at "
              f"--pace {args.pace}, at most {args.per_minute}/minute and {args.per_hour}/hour. Re-run with --apply to do it.")
    return 0


def gh_project_id(data, kind: str) -> str | None:
    node = ((data or {}).get("data") or {}).get(kind) or {}
    return (node.get("projectV2") or {}).get("id")


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--repo", default=default_repo(), help="owner/name (default: this clone's origin)")
    ap.add_argument("--apply", action="store_true", help="write to GitHub (default: dry run)")
    ap.add_argument("--iterations", help="load Tasks only for these iterations, e.g. 0-2 or 0,1 (Features are always loaded)")
    ap.add_argument("--update", action="store_true", help="also bring title, body, labels and milestone of existing issues up to date (only those that differ)")
    ap.add_argument("--close-superseded", action="store_true", help="close old Requirement/Test issues as not planned, pointing to the spec file")
    ap.add_argument("--dependencies", action="store_true", help="also record Feature 'Depends on' as GitHub blocked-by links (one call each)")
    ap.add_argument("--project-number", type=int, help="fallback: add each issue to this Project (prefer the auto-add workflow)")
    ap.add_argument("--pace", type=float, default=1.0, help="minimum seconds between writes (default 1.0; GitHub asks for at least 1)")
    ap.add_argument("--per-minute", type=int, default=60, help="most writes in any minute (default 60; GitHub's limit is 80)")
    ap.add_argument("--per-hour", type=int, default=400, help="most writes in any hour (default 400; GitHub's limit is 500)")
    ap.add_argument("--state", default=str(STATE_FILE), help=f"progress file (default {STATE_FILE.relative_to(ROOT)})")
    args = ap.parse_args(argv)
    if not args.repo:
        raise SystemExit("Give --repo owner/name")

    lock = Path(args.state).with_suffix(".lock")
    if args.apply:
        try:
            fd = os.open(lock, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
            os.write(fd, str(os.getpid()).encode())
            os.close(fd)
        except FileExistsError:
            raise SystemExit(f"Another load seems to be running ({lock} exists). If none is, delete that file and re-run.")
    resume = "Progress is saved: run the same command again to carry on from here."
    try:
        return run(args)
    except GiveUp as e:
        print(f"\nStopped: {e}\n{resume}")
        return 2
    except ApiError as e:
        print(f"\nStopped: {e}\n{resume}")
        return 1
    except KeyboardInterrupt:
        print(f"\nInterrupted. {resume}")
        return 130
    finally:
        if args.apply:
            lock.unlink(missing_ok=True)


if __name__ == "__main__":
    sys.exit(main())
