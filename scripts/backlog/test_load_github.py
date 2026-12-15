# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Tests for load_github.py against an in-memory fake of the GitHub REST API.

Run: python -m unittest scripts/backlog/test_load_github.py   (standard library only)

The fake keeps issues, labels, milestones, sub-issues and comments, and can be told
to throttle, fail after doing a write (as a 502 or a timeout can), or stop the run.
Time is simulated, so waits cost nothing.
"""

from __future__ import annotations

import io
import json
import re
import sys
import tempfile
import time as real_time
import types
import unittest
import urllib.error
from contextlib import redirect_stdout
from pathlib import Path
from unittest import mock
from urllib.parse import parse_qs, urlparse

sys.path.insert(0, str(Path(__file__).resolve().parent))
import load_github as lg  # noqa: E402

REPO = "owner/repo"

# backlog/TASKS.md was deleted after the real load, so the tests bring their own
# Tasks: made-up ones under the real Iteration 0 Features, two per Feature.
FAKE_TASKS = "\n".join(
    f"## {f}: Feature\n\n"
    + "".join(
        f"### {f}.T{n}: Fake task {n}\n- **Owning role:** architect\n- **Area:** docs\n- **Implements:** {f}.R1\n\n"
        f"**Done when**\n- [ ] It is done.\n\n"
        for n in (1, 2)
    )
    for f in ("M0-01", "M0-02", "M0-03", "M0-04", "M0-05")
)


class FakeClock:
    def __init__(self) -> None:
        self.now = 1_800_000_000.0
        self.slept = 0.0

    def time(self) -> float:
        return self.now

    monotonic = time

    def sleep(self, seconds: float) -> None:
        self.now += max(0.0, seconds)
        self.slept += max(0.0, seconds)

    def module(self):
        return types.SimpleNamespace(time=self.time, monotonic=self.monotonic, sleep=self.sleep,
                                     strftime=real_time.strftime, localtime=real_time.localtime)


class Response:
    def __init__(self, status: int, data, headers: dict[str, str]):
        self.status, self._body, self.headers = status, json.dumps(data).encode() if data is not None else b"", headers

    def read(self) -> bytes:
        return self._body

    def __enter__(self):
        return self

    def __exit__(self, *exc) -> None:
        return None


class FakeGitHub:
    """Just enough of GitHub's REST API for the loader."""

    def __init__(self, clock: FakeClock):
        self.clock = clock
        self.issues: dict[int, dict] = {}
        self.labels: set[str] = set()
        self.milestones: dict[str, int] = {}
        self.children: dict[int, list[int]] = {}  # parent number -> child ids
        self.comments: dict[int, list[str]] = {}
        self.blocked_by: set[tuple[int, int]] = set()
        self.next_number = 1
        self.faults: list[tuple[str, str, str]] = []  # (method, path regex, kind), each used once
        self.writes: list[tuple[float, str, str]] = []
        self.count = 0  # number of requests seen

    # -- helpers
    def add_issue(self, title: str, state: str = "open") -> dict:
        n = self.next_number
        self.next_number += 1
        issue = {"number": n, "id": 1000 + n, "node_id": f"I_{n}", "title": title, "body": "", "state": state,
                 "labels": [], "milestone": None}
        self.issues[n] = issue
        return issue

    def by_id(self, id_: str) -> list[dict]:
        return [i for i in self.issues.values() if i["title"].startswith(id_ + ":")]

    def fault(self, method: str, path: str) -> str | None:
        for i, (m, p, kind) in enumerate(self.faults):
            if m == method and re.search(p, path):
                del self.faults[i]
                return kind
        return None

    # -- urlopen
    def urlopen(self, req, timeout=None):
        self.count += 1
        method = req.get_method()
        url = urlparse(req.full_url)
        path, query = url.path, parse_qs(url.query)
        body = json.loads(req.data) if req.data else None
        if req.data is not None and req.get_header("Content-type") != "application/json":
            raise urllib.error.HTTPError(req.full_url, 415, "Unsupported Media Type", {},  # as GitHub does
                                         io.BytesIO(b'{"message":"Request bodies must declare Content-Type: application/json"}'))
        kind = self.fault(method, path)
        if kind == "interrupt":
            raise KeyboardInterrupt
        if kind == "secondary":
            raise urllib.error.HTTPError(req.full_url, 403, "Forbidden", {"retry-after": "30"},  # lower-case on purpose
                                         io.BytesIO(b'{"message":"You have exceeded a secondary rate limit."}'))
        if kind == "primary":
            raise urllib.error.HTTPError(req.full_url, 403, "Forbidden",
                                         {"X-Ratelimit-Remaining": "0", "X-Ratelimit-Reset": str(int(self.clock.now + 600))},
                                         io.BytesIO(b'{"message":"API rate limit exceeded"}'))
        if kind == "timeout-before":
            raise urllib.error.URLError(TimeoutError("timed out"))
        if method != "GET":
            self.writes.append((self.clock.now, method, path))
        status, data, headers = self.handle(method, path, query, body)
        if kind == "502-after":
            raise urllib.error.HTTPError(req.full_url, 502, "Bad Gateway", {}, io.BytesIO(b"bad gateway"))
        if kind == "timeout-after":
            raise urllib.error.URLError(TimeoutError("timed out"))
        if status >= 400:
            raise urllib.error.HTTPError(req.full_url, status, "error", {}, io.BytesIO(json.dumps(data).encode()))
        headers.setdefault("X-Ratelimit-Remaining", "4000")
        headers.setdefault("X-Ratelimit-Reset", str(int(self.clock.now + 3600)))
        return Response(status, data, headers)

    def page(self, items: list, query: dict, path: str):
        per = int(query.get("per_page", ["30"])[0])
        page = int(query.get("page", ["1"])[0])
        chunk = items[(page - 1) * per: page * per]
        headers = {}
        if page * per < len(items):
            q = "&".join(f"{k}={v[0]}" for k, v in query.items() if k != "page")
            headers["Link"] = f'<https://api.github.com{path}?{q}&page={page + 1}>; rel="next"'
        return 200, chunk, headers

    def handle(self, method: str, path: str, query: dict, body):
        base = f"/repos/{REPO}"
        rest = path[len(base):]
        if rest == "/issues" and method == "GET":
            items = sorted(self.issues.values(), key=lambda i: -i["number"])  # newest first, like GitHub
            return self.page(items, query, path)
        if rest == "/issues" and method == "POST":
            issue = self.add_issue(body["title"])
            issue.update(body=body.get("body", ""), labels=[{"name": l} for l in body.get("labels", [])],
                         milestone={"number": body["milestone"]} if body.get("milestone") else None)
            return 201, issue, {}
        if m := re.fullmatch(r"/issues/(\d+)", rest):
            issue = self.issues.get(int(m.group(1)))
            if issue is None:
                return 404, {"message": "Not Found"}, {}
            if method == "PATCH":
                if "labels" in body:
                    issue["labels"] = [{"name": l} for l in body["labels"]]
                if "milestone" in body:
                    issue["milestone"] = {"number": body["milestone"]}
                issue.update({k: v for k, v in body.items() if k in ("title", "body", "state")})
            return 200, issue, {}
        if m := re.fullmatch(r"/issues/(\d+)/sub_issues", rest):
            parent = int(m.group(1))
            if method == "GET":
                kids = [i for i in self.issues.values() if i["id"] in self.children.get(parent, [])]
                return self.page(kids, query, path)
            child = body["sub_issue_id"]
            if child in self.children.get(parent, []):
                return 422, {"message": "Validation Failed", "errors": [{"message": "Issue may not contain duplicate sub-issues"}]}, {}
            for kids in self.children.values():
                if child in kids:
                    kids.remove(child)
            self.children.setdefault(parent, []).append(child)
            return 201, {}, {}
        if m := re.fullmatch(r"/issues/(\d+)/comments", rest):
            n = int(m.group(1))
            if method == "GET":
                return self.page([{"body": b} for b in self.comments.get(n, [])], query, path)
            self.comments.setdefault(n, []).append(body["body"])
            return 201, {"body": body["body"]}, {}
        if m := re.fullmatch(r"/issues/(\d+)/dependencies/blocked_by", rest):
            pair = (int(m.group(1)), body["issue_id"])
            if pair in self.blocked_by:
                return 422, {"message": "already exists"}, {}
            self.blocked_by.add(pair)
            return 201, {}, {}
        if rest == "/labels":
            if method == "GET":
                return self.page([{"name": l} for l in sorted(self.labels)], query, path)
            if body["name"].lower() in {l.lower() for l in self.labels}:
                return 422, {"message": "already_exists"}, {}
            self.labels.add(body["name"])
            return 201, {}, {}
        if rest == "/milestones":
            if method == "GET":
                return self.page([{"title": t, "number": n} for t, n in self.milestones.items()], query, path)
            if body["title"] in self.milestones:
                return 422, {"message": "already_exists"}, {}
            self.milestones[body["title"]] = len(self.milestones) + 1
            return 201, {"number": self.milestones[body["title"]]}, {}
        raise AssertionError(f"fake GitHub has no route for {method} {path}")


class LoaderTest(unittest.TestCase):
    def setUp(self) -> None:
        self.tmp = tempfile.TemporaryDirectory()
        self.state = Path(self.tmp.name) / "state.json"
        self.clock = FakeClock()
        self.gh = FakeGitHub(self.clock)
        patches = [
            mock.patch.object(lg, "time", self.clock.module()),
            mock.patch.object(lg.urllib.request, "urlopen", self.gh.urlopen),
            mock.patch.dict(lg.os.environ, {"GITHUB_TOKEN": "test-token"}),
        ]
        for p in patches:
            p.start()
            self.addCleanup(p.stop)
        self.addCleanup(self.tmp.cleanup)
        tasks_file = Path(self.tmp.name) / "TASKS.md"
        tasks_file.write_text(FAKE_TASKS, encoding="utf-8")
        p = mock.patch.object(lg, "TASKS_FILE", tasks_file)
        p.start()
        self.addCleanup(p.stop)
        features = lg.read_features()
        lg.read_tasks(features)
        self.n_features = len(features)
        self.n_tasks0 = sum(len(f.tasks) for f in features.values() if f.iteration == 0)

    def load(self, *extra: str) -> tuple[int, str]:
        out = io.StringIO()
        with redirect_stdout(out):
            code = lg.main(["--repo", REPO, "--state", str(self.state), "--apply", "--iterations", "0", *extra])
        return code, out.getvalue()

    def assert_complete(self) -> None:
        for id_ in {i["title"].split(":")[0] for i in self.gh.issues.values()}:
            self.assertEqual(len(self.gh.by_id(id_)), 1, f"{id_} was created more than once")
        self.assertEqual(len(self.gh.issues), self.n_features + self.n_tasks0)
        self.assertEqual(sum(len(c) for c in self.gh.children.values()), self.n_tasks0)
        self.assertFalse(self.state.with_suffix(".lock").exists())
        self.assertEqual(self.gh.faults, [], "a fault the test set up was never hit")

    # ------------------------------------------------------------------ tests

    def test_fresh_load_then_rerun_writes_nothing(self) -> None:
        code, _ = self.load()
        self.assertEqual(code, 0)
        self.assert_complete()
        before = len(self.gh.writes)
        code, out = self.load()
        self.assertEqual(code, 0)
        self.assertEqual(len(self.gh.writes), before, out)
        self.assertIn("nothing to do", out)

    def test_rerun_without_state_file_reuses_issues_and_links(self) -> None:
        self.load()
        self.state.unlink()
        before = len(self.gh.writes)
        code, out = self.load()
        self.assertEqual(code, 0)
        self.assertEqual(len(self.gh.writes), before, out)

    def test_secondary_rate_limit_waits_as_asked_and_does_not_duplicate(self) -> None:
        self.gh.faults += [("POST", r"/issues$", "secondary"), ("POST", r"/sub_issues$", "secondary")]
        code, out = self.load()
        self.assertEqual(code, 0, out)
        self.assertIn("slow down; waiting 31s", out)  # honoured the lower-case retry-after header
        self.assert_complete()

    def test_primary_rate_limit_waits_for_reset(self) -> None:
        self.gh.faults.append(("POST", r"/issues$", "primary"))
        code, out = self.load()
        self.assertEqual(code, 0, out)
        self.assertRegex(out, r"slow down; waiting (60[0-2])s")
        self.assert_complete()

    def test_create_that_succeeded_before_a_502_or_timeout_is_not_repeated(self) -> None:
        self.gh.faults += [("POST", r"/issues$", "502-after"), ("POST", r"/issues$", "timeout-after"),
                           ("POST", r"/labels$", "timeout-before")]
        code, out = self.load()
        self.assertEqual(code, 0, out)
        self.assertEqual(out.count("had gone through"), 2)
        self.assert_complete()

    def test_interrupted_run_resumes_without_duplicates(self) -> None:
        self.gh.faults.append(("POST", r"/sub_issues$", "interrupt"))
        code, out = self.load()
        self.assertEqual(code, 130)
        self.assertIn("run the same command again", out)
        self.assertFalse(self.state.with_suffix(".lock").exists())
        code, out = self.load()
        self.assertEqual(code, 0, out)
        self.assert_complete()

    def test_write_budget_holds_across_a_restart(self) -> None:
        self.gh.faults.append(("POST", r"/issues$", "interrupt"))  # stop after labels and milestones
        self.load("--per-hour", "40", "--per-minute", "20")
        self.load("--per-hour", "40", "--per-minute", "20")
        times = [t for t, _, _ in self.gh.writes]
        for i, t in enumerate(times):
            in_hour = [u for u in times[i:] if u - t < 3600]
            in_minute = [u for u in times[i:] if u - t < 60]
            self.assertLessEqual(len(in_hour), 40)
            self.assertLessEqual(len(in_minute), 20)
            if i:
                self.assertGreaterEqual(t - times[i - 1], 1.0)
        self.assert_complete()

    def test_saved_issue_that_was_deleted_is_created_again(self) -> None:
        self.load()
        state = json.loads(self.state.read_text())
        gone = state["issues"]["M0-01"]["number"]
        del self.gh.issues[gone]
        code, out = self.load()
        self.assertEqual(code, 0, out)
        self.assertIn("no longer there", out)
        self.assertEqual(len(self.gh.by_id("M0-01")), 1)
        self.assert_complete()

    def test_duplicate_issues_are_reported_and_reused(self) -> None:
        self.gh.add_issue("M0-01: an old copy")
        self.gh.add_issue("M0-01: another old copy", state="closed")
        code, out = self.load()
        self.assertEqual(code, 0, out)
        self.assertIn("M0-01: #1, #2", out)
        self.assertEqual(len(self.gh.by_id("M0-01")), 2)  # nothing new; the open, oldest one is reused

    def test_update_only_patches_issues_that_differ(self) -> None:
        self.load()
        self.gh.issues[1]["body"] = "edited by hand"
        before = len(self.gh.writes)
        code, out = self.load("--update")
        self.assertEqual(code, 0, out)
        self.assertEqual(self.gh.writes[before:], [(self.gh.writes[-1][0], "PATCH", f"/repos/{REPO}/issues/1")])

    def test_close_superseded_comments_once_even_when_stopped_between(self) -> None:
        old = self.gh.add_issue("M0-01.R1: an old requirement issue")
        self.gh.faults.append(("PATCH", rf"/issues/{old['number']}$", "interrupt"))
        self.assertEqual(self.load("--close-superseded")[0], 130)
        code, out = self.load("--close-superseded")
        self.assertEqual(code, 0, out)
        self.assertEqual(old["state"], "closed")
        self.assertEqual(len(self.gh.comments[old["number"]]), 1)

    def test_second_run_refused_while_locked(self) -> None:
        self.state.with_suffix(".lock").write_text("123")
        with self.assertRaises(SystemExit) as stop:
            self.load()
        self.assertIn("Another load", str(stop.exception))
        self.assertEqual(self.gh.count, 0)

    def test_without_tasks_file_only_features_are_loaded(self) -> None:
        lg.TASKS_FILE.unlink()
        code, out = self.load()
        self.assertEqual(code, 0)
        self.assertIn("TASKS.md is not here", out)
        self.assertEqual(len(self.gh.issues), self.n_features)
        self.assertTrue(all(":" in i["title"] and ".T" not in i["title"].split(":")[0] for i in self.gh.issues.values()))
        self.assertEqual(sum(len(c) for c in self.gh.children.values()), 0)

    def test_dry_run_writes_nothing(self) -> None:
        out = io.StringIO()
        with redirect_stdout(out):
            lg.main(["--repo", REPO, "--state", str(self.state)])
        self.assertEqual(self.gh.writes, [])
        self.assertFalse(self.state.exists())
        self.assertIn("Plan:", out.getvalue())



class OnlyGitHubsApiTest(unittest.TestCase):
    def test_refuses_a_url_outside_the_api(self) -> None:
        gh = lg.GitHub("owner/repo", "test-token", lg.WriteBudget([], 0, 80, 500))
        with mock.patch.object(lg.urllib.request, "urlopen") as urlopen:
            for url in ("https://example.com/repos/x", "file:///etc/passwd", "https://api.github.com.evil/x"):
                with self.assertRaises(ValueError):
                    gh._send("GET", url, None)
            urlopen.assert_not_called()


if __name__ == "__main__":
    unittest.main()
