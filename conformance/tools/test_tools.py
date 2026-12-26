# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Conformance tests for Quorfee's tool server, driven only through its contract (contracts/tool-server).

They run `quorfee serve` as a black box, over the Model Context Protocol on standard input and output and over
the local HTTP endpoint, and check every tool's input and result against contracts/tool-server/
tool-server.schema.json (M1-04.V1). They check that an unauthenticated call and a call from someone other than
the owner are refused and logged, and that the owner's call succeeds (M1-04.V2). Callers come from
`quorfee token`, in a QUORFEE_HOME of the tests' own, so they never touch the account's real callers.

Run:   QUORFEE_CLI=/path/to/quorfee python -m unittest conformance/tools/test_tools.py
       Without QUORFEE_CLI the tests are skipped, unless QUORFEE_REQUIRE_CLI=1, as CI sets.
       The schema checks need jsonschema; QUORFEE_REQUIRE_JSONSCHEMA=1 makes them fail without it.

Standard library only, apart from jsonschema.
"""

from __future__ import annotations

import hashlib
import json
import os
import re
import shlex
import socket
import subprocess
import tempfile
import time
import unittest
import urllib.error
import urllib.request
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
CONTRACT = REPO / "contracts" / "tool-server"
CLI_CONTRACT = REPO / "contracts" / "cli"
COMMAND = shlex.split(os.environ.get("QUORFEE_CLI", ""), posix=os.name != "nt")
RUNTIME_TERMS = re.compile(r"Exception|System\.|\.NET|dotnet|stack trace|   at ", re.IGNORECASE)
TOOLS = ["status", "project.create", "profile.get", "profile.set", "requirements.draft", "change.request", "log.query"]
# The responsibility the tests' Changes name as their gate; a suite gets it from write_gate.
GATE = "approve-example-change"
# Each tool's input for these tests; each must meet the tool's published input schema.
INPUTS = {
    "status": {},
    "project.create": {"name": "Example Suite"},
    "profile.get": {},
    "profile.set": {
        "profile": '---\nformat: profile/2\ninterview: "setup"\nowner-type: "individual"\nowner: "Owner"\n---\n# Profile\n'
    },
    "requirements.draft": {},
    "change.request": {
        "title": "Turn on the review rule",
        "why": "Mistakes went out.",
        "affects": ["rules/review.md"],
        "gate": GATE,
    },
    "log.query": {},
}
# No proxy: the server is on this machine, and a proxy from the environment must not stand between.
LOCAL = urllib.request.build_opener(urllib.request.ProxyHandler({}))


def write_release(folder: Path, version: str) -> Path:
    """A small, valid bundle release, made exactly as the bundle contract says."""
    files = {
        "/".join(("contracts", "LICENSE")): "A licence text\n",
        "/".join(("roles", "example-role.md")): f"---\nformat: role/1\n---\n# Example role, as in {version}\n",
    }
    listed = []
    for path in sorted(files, key=lambda p: p.encode("utf-8")):
        target = folder / path
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(files[path].encode("utf-8"))
        listed.append({"path": path, "sha256": hashlib.sha256(files[path].encode("utf-8")).hexdigest()})
    manifest = {"format": "bundle/1", "id": "quorfee", "version": version, "formats": {"bundle": 1}, "files": listed}
    canonical = json.dumps(manifest, sort_keys=True, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    manifest["integrity"] = {"sha256": hashlib.sha256(canonical).hexdigest()}
    (folder / "bundle.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8", newline="\n")
    return folder


def write_gate(suite: Path) -> None:
    """Gives a suite a responsibility its Changes can name as their gate, as the responsibility contract says."""
    folder = suite / "responsibilities"
    folder.mkdir(parents=True, exist_ok=True)
    text = f'---\nformat: responsibility/1\nid: "{GATE}"\nname: "Approve an example change"\n---\n\nDecides Changes.\n'
    (folder / f"{GATE}.md").write_text(text, encoding="utf-8", newline="\n")


def free_port() -> int:
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as probe:
        probe.bind(("127.0.0.1", 0))
        return probe.getsockname()[1]


@unittest.skipUnless(COMMAND or os.environ.get("QUORFEE_REQUIRE_CLI") == "1", "QUORFEE_CLI isn't set")
class TheToolServer(unittest.TestCase):
    def setUp(self):
        self.assertTrue(COMMAND, "QUORFEE_CLI must name the quorfee program")
        self.scratch = tempfile.TemporaryDirectory()
        self.work = Path(self.scratch.name)
        self.home = self.work / "home"
        self.bundle = write_release(self.work / "bundle", "1.0.0")
        self.contract = json.loads((CONTRACT / "tool-server.schema.json").read_text(encoding="utf-8"))
        self.cli_schema = json.loads((CLI_CONTRACT / "cli.schema.json").read_text(encoding="utf-8"))
        self.owner = self.make_token("Owner", owner=True)
        self.other = self.make_token("Someone else", owner=False)

    def tearDown(self):
        self.scratch.cleanup()

    def environment(self, token: str | None = None) -> dict[str, str]:
        env = {k: v for k, v in os.environ.items() if k not in ("QUORFEE_TOKEN", "QUORFEE_HOME")}
        env["QUORFEE_HOME"] = str(self.home)
        if token is not None:
            env["QUORFEE_TOKEN"] = token
        return env

    def validate(self, document, schema: dict) -> None:
        try:
            import jsonschema
        except ImportError:
            if os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1":
                self.fail("jsonschema is not installed, and CI needs the schema checks to run")
            return
        jsonschema.Draft202012Validator(schema).validate(document)

    def result_schema(self) -> dict:
        return self.contract

    def input_schema(self, tool: str) -> dict:
        return {"$schema": self.contract["$schema"], "$defs": self.contract["$defs"], "$ref": f"#/$defs/inputs/{tool}"}

    def start(self, *args: str, token: str | None = None, stdin=subprocess.PIPE) -> subprocess.Popen:
        """Starts the program under test, the only place these tests do."""
        # The command is the program under test, which the person running these tests names in QUORFEE_CLI, and
        # the arguments are this file's own. It runs from an argument list with no shell, so nothing is injected.
        return subprocess.Popen(  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-audit
            [  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-tainted-env-args
                *COMMAND,
                *args,
            ],
            stdin=stdin,
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
            env=self.environment(token),
        )

    def run_to_end(self, *args: str, token: str | None = None, input_text: str = "") -> tuple[int, str, str]:
        process = self.start(*args, token=token)
        try:
            out, err = process.communicate(input_text.encode("utf-8"), timeout=60)
        except subprocess.TimeoutExpired:
            process.kill()
            process.communicate()
            self.fail(f"quorfee {' '.join(args)} didn't finish within 60 seconds")
        return process.returncode, out.decode("utf-8"), err.decode("utf-8")

    def make_token(self, name: str, owner: bool) -> str:
        code, out, err = self.run_to_end("--json", "token", "--name", name)
        self.assertEqual(code, 0, out + err)
        output = json.loads(out)
        self.validate(output, self.cli_schema)
        self.assertEqual(output["caller"]["owner"], owner)
        self.assertRegex(output["token"], r"^qft_[A-Za-z0-9_-]{43}$")
        return output["token"]

    def log(self) -> list[dict]:
        path = self.home / "access.log"
        text = path.read_text(encoding="utf-8")
        self.assertNotIn("qft_", text, "the access log must never hold a token")
        return [json.loads(line) for line in text.splitlines() if line]

    # --- The Model Context Protocol, on standard input and output ---

    def mcp(self, token: str | None, *messages: dict, repository: Path | None = None) -> list[dict]:
        lines = "".join(json.dumps(m) + "\n" for m in messages)
        code, out, err = self.run_to_end(
            "serve",
            "--repository",
            str(repository or self.work / "suite"),
            "--bundle",
            str(self.bundle),
            token=token,
            input_text=lines,
        )
        self.assertEqual(code, 0, err)
        self.assertNotRegex(out, RUNTIME_TERMS)
        return [json.loads(line) for line in out.splitlines() if line]

    @staticmethod
    def initialize(version: str = "2025-06-18") -> dict:
        return {
            "jsonrpc": "2.0",
            "id": 0,
            "method": "initialize",
            "params": {
                "protocolVersion": version,
                "capabilities": {},
                "clientInfo": {"name": "conformance", "version": "1"},
            },
        }

    @staticmethod
    def call(identifier: int, tool: str, arguments: dict) -> dict:
        return {
            "jsonrpc": "2.0",
            "id": identifier,
            "method": "tools/call",
            "params": {"name": tool, "arguments": arguments},
        }

    def test_every_tool_s_input_and_result_meet_the_published_schema_over_mcp(self):
        """M1-04.V1, over the Model Context Protocol."""
        listing = {"jsonrpc": "2.0", "id": 1, "method": "tools/list"}
        calls = [self.call(10 + i, tool, INPUTS[tool]) for i, tool in enumerate(TOOLS)]
        answers = self.mcp(self.owner, self.initialize(), listing, *calls)
        by_id = {a["id"]: a for a in answers}

        self.assertEqual(by_id[0]["result"]["protocolVersion"], "2025-06-18")
        listed = {t["name"]: t for t in by_id[1]["result"]["tools"]}
        self.assertEqual(sorted(listed), sorted(TOOLS))
        for tool in TOOLS:
            self.assertEqual(listed[tool]["inputSchema"], self.contract["$defs"]["inputs"][tool], tool)
            self.assertEqual(
                listed[tool]["outputSchema"]["properties"]["format"],
                self.contract["$defs"]["result"]["properties"]["format"],
            )

        for i, tool in enumerate(TOOLS):
            self.validate(INPUTS[tool], self.input_schema(tool))
            result = by_id[10 + i]["result"]
            structured = result["structuredContent"]
            self.validate(structured, self.result_schema())
            self.assertEqual(json.loads(result["content"][0]["text"]), structured)
            self.assertEqual(structured["tool"], tool)
            self.assertEqual(result["isError"], structured["outcome"] != "done")

        outcomes = {tool: by_id[10 + i]["result"]["structuredContent"]["outcome"] for i, tool in enumerate(TOOLS)}
        self.assertEqual(outcomes["project.create"], "done")
        self.assertEqual(outcomes["status"], "problems", "status runs first, on a folder that isn't a suite yet")
        self.assertEqual(outcomes["profile.get"], "done")
        self.assertTrue((self.work / "suite" / "suite.md").is_file())

    def test_input_that_doesnt_meet_the_schema_is_refused(self):
        answers = self.mcp(
            self.owner,
            self.initialize(),
            self.call(1, "project.create", {"name": 5}),
            self.call(2, "status", {"unknown": True}),
            self.call(3, "no.such.tool", {}),
        )
        by_id = {a["id"]: a for a in answers}
        for identifier in (1, 2):
            structured = by_id[identifier]["result"]["structuredContent"]
            self.validate(structured, self.result_schema())
            self.assertEqual(structured["outcome"], "usage")
            self.assertTrue(by_id[identifier]["result"]["isError"])
        self.assertEqual(by_id[3]["error"]["code"], -32602)
        self.assertFalse((self.work / "suite").exists())

    def test_unauthenticated_and_non_owner_calls_are_refused_and_logged_over_mcp(self):
        """M1-04.V2, over the Model Context Protocol."""
        create = self.call(1, "project.create", INPUTS["project.create"])
        nobody = self.mcp(None, self.initialize(), create)[1]
        wrong = self.mcp("qft_" + "A" * 43, self.initialize(), create)[1]
        other = self.mcp(self.other, self.initialize(), create)[1]

        self.assertEqual(nobody["error"]["code"], -32001)
        self.assertEqual(wrong["error"]["code"], -32001)
        self.assertEqual(other["error"]["code"], -32003)
        for refused, outcome in ((nobody, "unauthenticated"), (wrong, "unauthenticated"), (other, "forbidden")):
            self.validate(refused["error"]["data"], self.result_schema())
            self.assertEqual(refused["error"]["data"]["outcome"], outcome)
        self.assertFalse((self.work / "suite").exists(), "a refused call must change nothing")

        owner = self.mcp(self.owner, self.initialize(), create)[1]
        self.assertEqual(owner["result"]["structuredContent"]["outcome"], "done")

        calls = [e for e in self.log() if e["request"] == "tools/call project.create"]
        self.assertEqual(
            [(e["transport"], e["caller"], e["decision"]) for e in calls],
            [
                ("mcp", None, "unauthenticated"),
                ("mcp", None, "unauthenticated"),
                ("mcp", "Someone else", "forbidden"),
                ("mcp", "Owner", "allowed"),
            ],
        )
        self.assertEqual(calls[-1]["outcome"], "done")

    # --- The local HTTP endpoint ---

    def serve_http(self) -> tuple[subprocess.Popen, str]:
        port = free_port()
        process = self.start(
            "serve",
            "--http",
            "--port",
            str(port),
            "--repository",
            str(self.work / "suite"),
            "--bundle",
            str(self.bundle),
            stdin=subprocess.DEVNULL,
        )
        self.addCleanup(self.stop, process)
        base = f"http://localhost:{port}/"
        # Ready once it answers, at localhost as a client finds it: the listener may have taken localhost's IPv6
        # address, its IPv4 one, or both, so probing one address of our own choosing could wait forever.
        deadline = time.monotonic() + 30
        while time.monotonic() < deadline:
            if process.poll() is not None:
                self.fail(f"quorfee serve --http ended early: {process.stderr.read().decode('utf-8', 'replace')}")
            try:
                LOCAL.open(base + "tools", timeout=2).close()
                return process, base
            except urllib.error.HTTPError:
                return process, base
            except OSError:
                time.sleep(0.2)
        process.kill()
        _, err = process.communicate()
        self.fail(
            "quorfee serve --http didn't answer at localhost within 30 seconds: " + err.decode("utf-8", "replace")
        )

    @staticmethod
    def stop(process: subprocess.Popen) -> None:
        if process.poll() is None:
            process.terminate()
            try:
                process.wait(timeout=10)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait()
        process.stdout.close()
        process.stderr.close()

    def http(self, base: str, method: str, path: str, token: str | None, body: dict | None = None) -> tuple[int, dict]:
        data = None if body is None else json.dumps(body).encode("utf-8")
        request = urllib.request.Request(base + path, data=data, method=method)
        if data is not None:
            request.add_header("Content-Type", "application/json")
        elif method == "POST":
            request.data = b""
        if token is not None:
            request.add_header("Authorization", f"Bearer {token}")
        try:
            with LOCAL.open(request, timeout=30) as response:
                status, text = response.status, response.read().decode("utf-8")
        except urllib.error.HTTPError as refused:
            status, text = refused.code, refused.read().decode("utf-8")
        self.assertNotRegex(text, RUNTIME_TERMS)
        return status, json.loads(text)

    def test_every_tool_s_input_and_result_meet_the_published_schema_over_http(self):
        """M1-04.V1, over the local HTTP endpoint."""
        _, base = self.serve_http()
        status, listing = self.http(base, "GET", "tools", self.owner)
        self.assertEqual(status, 200)
        listed = {t["name"]: t for t in listing["tools"]}
        self.assertEqual(sorted(listed), sorted(TOOLS))
        for tool in TOOLS:
            self.assertEqual(listed[tool]["inputSchema"], self.contract["$defs"]["inputs"][tool], tool)

        for tool in TOOLS:
            self.validate(INPUTS[tool], self.input_schema(tool))
            status, result = self.http(base, "POST", f"tools/{tool}", self.owner, INPUTS[tool])
            self.assertEqual(status, 200, result)
            self.validate(result, self.result_schema())
            self.assertEqual(result["tool"], tool)
        self.assertTrue((self.work / "suite" / "suite.md").is_file())

        status, result = self.http(base, "POST", "tools/project.create", self.owner, {"name": 5})
        self.assertEqual(status, 400)
        self.validate(result, self.result_schema())
        status, result = self.http(base, "POST", "tools/no.such.tool", self.owner, {})
        self.assertEqual(status, 404)
        self.validate(result, self.result_schema())

    def test_unauthenticated_and_non_owner_calls_are_refused_and_logged_over_http(self):
        """M1-04.V2, over the local HTTP endpoint."""
        _, base = self.serve_http()
        body = INPUTS["project.create"]

        for token, expected, outcome in (
            (None, 401, "unauthenticated"),
            ("qft_" + "A" * 43, 401, "unauthenticated"),
            (self.other, 403, "forbidden"),
        ):
            status, result = self.http(base, "POST", "tools/project.create", token, body)
            self.assertEqual(status, expected)
            self.validate(result, self.result_schema())
            self.assertEqual(result["outcome"], outcome)
        status, _ = self.http(base, "GET", "tools", None)
        self.assertEqual(status, 401)
        self.assertFalse((self.work / "suite").exists(), "a refused call must change nothing")

        status, result = self.http(base, "POST", "tools/project.create", self.owner, body)
        self.assertEqual((status, result["outcome"]), (200, "done"))

        calls = [e for e in self.log() if e["transport"] == "http" and "project.create" in e["request"]]
        self.assertEqual(
            [(e["caller"], e["decision"]) for e in calls],
            [
                (None, "unauthenticated"),
                (None, "unauthenticated"),
                ("Someone else", "forbidden"),
                ("Owner", "allowed"),
            ],
        )
        self.assertEqual(calls[-1]["outcome"], "done")

    def test_changes_requested_in_chat_are_found_by_querying_the_log_from_chat(self):
        """M2-06.V1, the chat half: a profile change and a rule change requested over MCP, then found over both ways in."""
        suite = self.work / "suite"
        suite.mkdir()
        write_gate(suite)
        rule = {
            "title": "Turn on the review rule",
            "why": "Mistakes went out.",
            "affects": ["rules/review.md"],
            "gate": GATE,
        }
        profile = {
            "title": "Publish weekly",
            "why": "Readers asked for one day.",
            "affects": ["profile.md"],
            "gate": GATE,
        }
        answers = self.mcp(
            self.owner, self.initialize(), self.call(1, "change.request", rule), self.call(2, "change.request", profile)
        )
        by_id = {a["id"]: a["result"]["structuredContent"] for a in answers if a["id"]}
        for identifier, title in ((1, "Turn on the review rule"), (2, "Publish weekly")):
            self.validate(by_id[identifier], self.result_schema())
            self.assertEqual(by_id[identifier]["outcome"], "done", by_id[identifier])
            self.assertEqual(by_id[identifier]["change"]["title"], title)
            self.assertEqual(by_id[identifier]["change"]["requestedBy"], "Owner")
            self.assertTrue((suite / by_id[identifier]["change"]["path"]).is_file())

        answers = self.mcp(self.owner, self.initialize(), self.call(1, "log.query", {"record": "change"}))
        over_mcp = answers[1]["result"]["structuredContent"]
        _, base = self.serve_http()
        status, over_http = self.http(base, "POST", "tools/log.query", self.owner, {})
        self.assertEqual(status, 200)
        for result in (over_mcp, over_http):
            self.validate(result, self.result_schema())
            self.assertEqual(result["outcome"], "done", result)
            self.assertEqual(
                [(e["id"], e["event"], e["title"]) for e in result["entries"]],
                [("0001", "proposed", "Turn on the review rule"), ("0002", "proposed", "Publish weekly")],
            )

    def test_decisions_are_found_by_querying_the_log_from_chat(self):
        """M2-06.V4, the chat half: decisions recorded from the command line are found over both ways in."""
        suite = self.work / "suite"
        suite.mkdir()
        write_gate(suite)
        for step in (
            ("--propose", "--title", "Plain text", "--gate", GATE, "--by", "example-writer"),
            ("--accept", "0001", "--by", "Owner"),
        ):
            code, out, err = self.run_to_end("decision", "--repository", str(suite), *step)
            self.assertEqual(code, 0, out + err)

        answers = self.mcp(self.owner, self.initialize(), self.call(1, "log.query", {"record": "decision"}))
        over_mcp = answers[1]["result"]["structuredContent"]
        _, base = self.serve_http()
        status, over_http = self.http(base, "POST", "tools/log.query", self.owner, {"record": "decision", "id": "0001"})
        self.assertEqual(status, 200)
        for result in (over_mcp, over_http):
            self.validate(result, self.result_schema())
            self.assertEqual(result["outcome"], "done", result)
            self.assertEqual(
                [(e["id"], e["event"], e["title"]) for e in result["entries"]],
                [("0001", "proposed", "Plain text"), ("0001", "accepted", "Plain text")],
            )

    def test_the_contract_s_worked_example_meets_its_schema(self):
        example = json.loads((CONTRACT / "examples" / "status.json").read_text(encoding="utf-8"))
        self.validate(example, self.result_schema())


if __name__ == "__main__":
    unittest.main()
