# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""The repository capability's contract tests (M2-07.V1): any repository adapter, driven only through the capability
contract (contracts/capabilities/repository, repository/1) and the adapter protocol (ADR 0003).

Every adapter named is run through the same story: record, read at a point, refuse a change made from an old reading,
propose, accept, withdraw, refuse a proposal that no longer applies, report access, and export. Every input sent and
every result received is checked against the contract's schema, and every export against the neutral history format
(repository-history/1) and its rules. Then a suite is moved between each pair of adapters, export then import, and
the history must come out the same in all but its ids (contract rule 7).

The adapters tested:

  - the test-only plain-folder adapter beside this file, always: a folder with an append-only change log, and no
    version control at all;
  - the adapter package folder that QUORFEE_REPOSITORY_ADAPTER names, as CI names the reference adapter. Until the
    adapter manifest says how an adapter is started (M4-03), a package here is a folder holding its declaration,
    repository.json, and an adapter.py run with this Python. Without it, those tests are skipped, unless
    QUORFEE_REQUIRE_REPOSITORY_ADAPTER=1.

The schema checks need jsonschema; QUORFEE_REQUIRE_JSONSCHEMA=1 makes them fail without it. Standard library
otherwise.

Run: QUORFEE_REPOSITORY_ADAPTER=/path/to/adapter python -m unittest conformance/repository/test_repository_capability.py
"""

from __future__ import annotations

import base64
import hashlib
import json
import os
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
CONTRACT = HERE.parents[1] / "contracts" / "capabilities" / "repository"
OPERATIONS = ["read", "history", "record", "propose", "proposals", "accept", "withdraw", "access", "export", "import"]
STATUSES = {"done", "needs-choice", "refused", "failed"}

SAM = {"kind": "person", "name": "Sam Example"}
ARCHITECT = {"kind": "ai-role", "role": "architect", "provider": "example-provider", "model": "example-model-1"}
SUITE_MD = '---\nformat: suite/1\nid: "example-suite"\nname: "Example Suite"\nversion: "0.1.0"\n---\n# Example Suite\n'
PICTURE = bytes(range(256)) * 4


def adapters() -> dict[str, Path]:
    found = {"plain-folder": HERE / "plain-folder"}
    named = os.environ.get("QUORFEE_REPOSITORY_ADAPTER")
    if named:
        found["named"] = Path(named).resolve()
    return found


def text(path: str, content: str) -> dict:
    return {"path": path, "action": "write", "encoding": "utf-8", "content": content}


def binary(path: str, content: bytes) -> dict:
    return {"path": path, "action": "write", "encoding": "base64", "content": base64.b64encode(content).decode()}


def contents(files: list[dict]) -> dict[str, bytes]:
    out = {}
    for f in files:
        data = f["content"].encode() if f["encoding"] == "utf-8" else base64.b64decode(f["content"])
        out[f["path"]] = data
    return out


class Schemas:
    """The contract's schemas, with jsonschema if it is installed."""

    def __init__(self, case: unittest.TestCase):
        try:
            import jsonschema
            from referencing import Registry, Resource
        except ImportError:
            if os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1":
                case.fail("jsonschema is not installed, and CI needs the schema checks to run")
            self.registry = None
            return
        self.jsonschema = jsonschema
        self.capability = json.loads((CONTRACT / "repository.schema.json").read_text(encoding="utf-8"))
        self.history = json.loads((CONTRACT / "history.schema.json").read_text(encoding="utf-8"))
        self.registry = Registry().with_resources(
            (s["$id"], Resource.from_contents(s)) for s in (self.capability, self.history)
        )

    def check(self, ref: str, document) -> None:
        """Validates against a part of the capability schema, such as #/$defs/inputs/properties/read."""
        if self.registry is None:
            return
        schema = {"$ref": f"{self.capability['$id']}{ref}"}
        self.jsonschema.Draft202012Validator(schema, registry=self.registry).validate(document)

    def check_history(self, document) -> None:
        if self.registry is None:
            return
        self.jsonschema.Draft202012Validator(self.history, registry=self.registry).validate(document)


class Adapter:
    """One adapter package, run in one repository folder, one process per operation."""

    def __init__(self, case: unittest.TestCase, package: Path, folder: Path, schemas: Schemas):
        self.case, self.package, self.folder, self.schemas = case, package, folder, schemas

    def call(self, operation: str, data: dict, expect: str = "done") -> dict:
        self.schemas.check(f"#/$defs/inputs/properties/{operation}", data)
        request = {"protocol": "1.0", "capability": "repository", "operation": operation, "input": data}
        # The program is the adapter under test, which the person running these tests names in QUORFEE_REPOSITORY_ADAPTER
        # (or the test-only one beside this file), run with this Python from an argument list with no shell, so nothing is
        # injected.
        done = subprocess.run(  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-audit
            [sys.executable, str(self.package / "adapter.py")],
            cwd=self.folder,
            input=json.dumps(request).encode(),
            capture_output=True,
            timeout=60,
            check=False,
        )
        self.case.assertEqual(done.returncode, 0, done.stderr.decode())
        response = json.loads(done.stdout.decode("utf-8"))
        self.case.assertIn(response["status"], STATUSES)
        self.case.assertIsInstance(response["informers"], list)
        self.case.assertEqual(response["status"], expect, f"{operation}: {response}")
        if expect == "done":
            self.schemas.check(f"#/$defs/results/properties/{operation}", response["result"])
        if expect == "refused":
            self.case.assertTrue(response["result"]["reason"].strip())
        if expect == "needs-choice":
            self.case.assertTrue(response["informers"])
            for informer in response["informers"]:
                self.case.assertTrue(informer["summary"] and informer["options"] and informer["recommended"])
        return response


def story(adapter: Adapter) -> dict:
    """The capability's whole story on an empty repository. Returns the points and proposals it made."""
    case = adapter.case
    adapter.call("read", {"paths": ["suite.md"]}, expect="refused")
    case.assertEqual(adapter.call("history", {})["result"]["changes"], [])
    case.assertEqual(adapter.call("proposals", {})["result"]["proposals"], [])

    first = [text("suite.md", SUITE_MD), binary("theme/logo.bin", PICTURE), text("rules/keep.md", "# Keep\n")]
    c1 = adapter.call("record", {"by": SAM, "why": "Start the suite.", "files": first})["result"]["point"]

    # Rule 3: read at a point gives exactly the bytes recorded there, for a file or a whole folder.
    read = adapter.call("read", {"paths": ["suite.md", "theme", "nowhere.md"], "at": c1})["result"]
    case.assertEqual(read["at"], c1)
    case.assertEqual(contents(read["files"]), {"suite.md": SUITE_MD.encode(), "theme/logo.bin": PICTURE})
    case.assertEqual(read["missing"], ["nowhere.md"])

    c2 = adapter.call(
        "record",
        {
            "by": ARCHITECT,
            "why": "Name the suite's purpose.",
            "base": c1,
            "files": [text("suite.md", SUITE_MD + "\nFor a club.\n")],
        },
    )["result"]["point"]
    # Rule 6: a change made from an old reading is refused.
    stale = {"by": SAM, "why": "From an old reading.", "base": c1, "files": [text("suite.md", "overwritten\n")]}
    adapter.call("record", stale, expect="refused")

    # A proposal held apart until its gate passes, then accepted.
    add_rule = [text("rules/review.md", "# Every change is reviewed\n")]
    p1 = adapter.call("propose", {"by": ARCHITECT, "why": "Add a review rule.", "files": add_rule})["result"][
        "proposal"
    ]
    listed = adapter.call("proposals", {"state": "open"})["result"]["proposals"]
    case.assertEqual([(p["id"], p["base"], p["state"]) for p in listed], [(p1, c2, "open")])
    case.assertNotIn("files", listed[0])
    one = adapter.call("proposals", {"id": p1})["result"]["proposals"][0]
    case.assertEqual(contents(one["files"]), {"rules/review.md": b"# Every change is reviewed\n"})
    case.assertEqual(adapter.call("read", {"paths": ["rules/review.md"]})["result"]["missing"], ["rules/review.md"])
    accept = {"proposal": p1, "by": SAM, "gate": "approve-suite-change", "change": "0001"}
    c3 = adapter.call("accept", accept)["result"]["point"]
    adapter.call("accept", accept, expect="refused")

    # A proposal withdrawn keeps its record, and can't then be accepted.
    p2 = adapter.call(
        "propose",
        {"by": ARCHITECT, "why": "Drop the keep rule.", "files": [{"path": "rules/keep.md", "action": "remove"}]},
    )["result"]["proposal"]
    withdrawn = adapter.call("withdraw", {"proposal": p2, "by": SAM, "why": "Not needed after all."})["result"]
    case.assertEqual(withdrawn, {"proposal": p2, "state": "withdrawn"})
    adapter.call("accept", {"proposal": p2, "by": SAM, "gate": "approve-suite-change"}, expect="refused")

    # Rule 5: a proposal touching a file changed since its base needs a choice; one that doesn't is accepted.
    p3 = adapter.call(
        "propose", {"by": ARCHITECT, "why": "Rename the suite.", "base": c1, "files": [text("suite.md", "renamed\n")]}
    )["result"]["proposal"]
    adapter.call("accept", {"proposal": p3, "by": SAM, "gate": "approve-suite-change"}, expect="needs-choice")
    p4 = adapter.call(
        "propose", {"by": SAM, "why": "Add a glossary.", "base": c1, "files": [text("glossary.md", "# Words\n")]}
    )["result"]["proposal"]
    c4 = adapter.call("accept", {"proposal": p4, "by": SAM, "gate": "approve-suite-change"})["result"]["point"]
    after = adapter.call("read", {"paths": ["suite.md", "glossary.md", "rules"]})["result"]
    case.assertEqual(after["at"], c4)
    case.assertEqual(
        contents(after["files"]),
        {
            "suite.md": (SUITE_MD + "\nFor a club.\n").encode(),
            "glossary.md": b"# Words\n",
            "rules/keep.md": b"# Keep\n",
            "rules/review.md": b"# Every change is reviewed\n",
        },
    )

    # Removing a file: gone from the accepted state, still there at the earlier point (rule 1).
    c5 = adapter.call(
        "record",
        {"by": SAM, "why": "Drop the keep rule.", "base": c4, "files": [{"path": "rules/keep.md", "action": "remove"}]},
    )["result"]["point"]
    case.assertEqual(adapter.call("read", {"paths": ["rules/keep.md"]})["result"]["missing"], ["rules/keep.md"])
    case.assertEqual(
        contents(adapter.call("read", {"paths": ["rules/keep.md"], "at": c3})["result"]["files"]),
        {"rules/keep.md": b"# Keep\n"},
    )

    # History: newest first, each change after its parents, filtered by path and limited.
    changes = adapter.call("history", {})["result"]["changes"]
    case.assertEqual([c["id"] for c in changes], [c5, c4, c3, c2, c1])
    case.assertEqual(changes[-1]["parents"], [])
    for change in changes[:-1]:
        case.assertTrue(change["parents"], "every change but the first has a parent (rule 4)")
    case.assertEqual(changes[3]["by"], ARCHITECT)
    case.assertEqual(changes[3]["why"], "Name the suite's purpose.")
    case.assertEqual(changes[2]["accepted"], accept)
    case.assertEqual(changes[2]["by"], ARCHITECT, "an accepted change is the proposer's")
    case.assertEqual(changes[2]["files"], [{"path": "rules/review.md", "action": "write"}])
    case.assertEqual(changes[0]["files"], [{"path": "rules/keep.md", "action": "remove"}])
    case.assertNotIn("accepted", changes[0])
    rules = adapter.call("history", {"path": "rules"})["result"]["changes"]
    case.assertEqual([c["id"] for c in rules], [c5, c3, c1])
    case.assertEqual(
        [c["id"] for c in adapter.call("history", {"path": "rules", "limit": 1})["result"]["changes"]], [c5]
    )
    case.assertEqual([c["id"] for c in adapter.call("history", {"from": c2})["result"]["changes"]], [c2, c1])

    states = {p["id"]: p["state"] for p in adapter.call("proposals", {})["result"]["proposals"]}
    case.assertEqual(states, {p1: "accepted", p2: "withdrawn", p3: "open", p4: "accepted"})
    gone = adapter.call("proposals", {"id": p2})["result"]["proposals"][0]
    case.assertEqual((gone["withdrawn"]["by"], gone["withdrawn"]["why"]), (SAM, "Not needed after all."))

    # Access: reported, and never granted beyond what the adapter can do without saying so (rule 8).
    access = adapter.call("access", {})["result"]
    if access["granularity"] == "none":
        adapter.call("access", {"grant": [{"who": SAM, "can": ["read"]}]}, expect="needs-choice")

    adapter.call("proposals", {"id": "no-such-proposal"}, expect="refused")
    return {"changes": [c1, c2, c3, c4, c5], "proposals": [p1, p2, p3, p4]}


def check_export(case: unittest.TestCase, schemas: Schemas, folder: Path) -> dict:
    """The neutral history format's schema and the rules it can't express."""
    doc = json.loads((folder / "history.json").read_text(encoding="utf-8"))
    schemas.check_history(doc)
    seen: list[str] = []
    named = set()
    last = ""
    for i, change in enumerate(doc["changes"]):
        case.assertNotIn(change["id"], seen, "ids are unique")
        case.assertEqual(bool(change["parents"]), i > 0, "only the first change has no parents")
        for parent in change["parents"]:
            case.assertIn(parent, seen, "a change comes after its parents")
        case.assertGreaterEqual(change["time"], last, "times never go backwards")
        last = change["time"]
        seen.append(change["id"])
        named |= {f["sha256"] for f in change["files"] if "sha256" in f}
    proposals = {p["id"]: p for p in doc["proposals"]}
    case.assertEqual(len(proposals), len(doc["proposals"]), "proposal ids are unique")
    for p in doc["proposals"]:
        case.assertIn(p["base"], seen)
        named |= {f["sha256"] for f in p["files"] if "sha256" in f}
    acceptances = [c["accepted"]["proposal"] for c in doc["changes"] if "accepted" in c]
    for pid in acceptances:
        case.assertEqual(proposals[pid]["state"], "accepted")
    case.assertEqual(sorted(acceptances), sorted(p["id"] for p in doc["proposals"] if p["state"] == "accepted"))
    kept = {f.name for f in (folder / "files").iterdir()}
    case.assertEqual(kept, named, "files/ holds every content named and nothing else")
    for name in kept:
        case.assertEqual(hashlib.sha256((folder / "files" / name).read_bytes()).hexdigest(), name)
    return doc


def without_ids(doc: dict) -> dict:
    """An export with each id replaced by its place, so two adapters' exports can be compared (rule 7)."""
    ids = {c["id"]: f"change {i + 1}" for i, c in enumerate(doc["changes"])}
    ids |= {p["id"]: f"proposal {i + 1}" for i, p in enumerate(doc["proposals"])}

    def files(items: list[dict]) -> list[dict]:
        return sorted(items, key=lambda f: f["path"])

    changes = []
    for c in doc["changes"]:
        out = {k: c[k] for k in ("by", "time", "why")}
        out["parents"] = [ids[p] for p in c["parents"]]
        out["files"] = files(c["files"])
        if "accepted" in c:
            out["accepted"] = {**c["accepted"], "proposal": ids[c["accepted"]["proposal"]]}
        changes.append(out)
    proposals = []
    for p in doc["proposals"]:
        out = {k: p[k] for k in ("by", "time", "why", "state")}
        out["base"] = ids[p["base"]]
        out["files"] = files(p["files"])
        if "withdrawn" in p:
            out["withdrawn"] = p["withdrawn"]
        proposals.append(out)
    return {"changes": changes, "proposals": proposals}


class RepositoryCapabilityTests(unittest.TestCase):
    def setUp(self):
        self.schemas = Schemas(self)
        self.work = Path(tempfile.mkdtemp(prefix="quorfee-repository-"))
        self.addCleanup(shutil.rmtree, self.work, ignore_errors=True)

    def packages(self) -> dict[str, Path]:
        found = adapters()
        if "named" not in found and os.environ.get("QUORFEE_REQUIRE_REPOSITORY_ADAPTER") == "1":
            self.fail("QUORFEE_REPOSITORY_ADAPTER isn't set, and CI needs the reference adapter tested")
        return found

    def repository(self, name: str, package: Path) -> Adapter:
        folder = self.work / f"{name}-{len(list(self.work.iterdir()))}"
        folder.mkdir()
        return Adapter(self, package, folder, self.schemas)

    def test_declaration(self):
        for name, package in self.packages().items():
            with self.subTest(adapter=name):
                declaration = json.loads((package / "repository.json").read_text(encoding="utf-8"))
                self.schemas.check("#", declaration)
                self.assertEqual(declaration["contract"], "repository/1")
                self.assertTrue(set(OPERATIONS) <= set(declaration["operations"]))

    def test_story(self):
        for name, package in self.packages().items():
            with self.subTest(adapter=name):
                story(self.repository(name, package))

    def test_refuses_what_it_does_not_meet(self):
        for name, package in self.packages().items():
            with self.subTest(adapter=name):
                adapter = self.repository(name, package)
                for request in (
                    {"protocol": "1.0", "capability": "repository", "operation": "rewrite", "input": {}},
                    {"protocol": "1.0", "capability": "issues", "operation": "read", "input": {"paths": ["a"]}},
                    {"protocol": "9.0", "capability": "repository", "operation": "history", "input": {}},
                ):
                    # The program is the adapter under test, which the person running these tests names in QUORFEE_REPOSITORY_ADAPTER
                    # (or the test-only one beside this file), run with this Python from an argument list with no shell, so nothing is
                    # injected.
                    done = subprocess.run(  # nosemgrep: python.lang.security.audit.dangerous-subprocess-use-audit
                        [sys.executable, str(package / "adapter.py")],
                        cwd=adapter.folder,
                        input=json.dumps(request).encode(),
                        capture_output=True,
                        timeout=60,
                        check=False,
                    )
                    self.assertEqual(json.loads(done.stdout)["status"], "refused", request)

    def test_export_then_import_keeps_the_history(self):
        """Rule 7, and M2-07.V1: a suite moves from each adapter to each other, and back, keeping its history."""
        packages = self.packages()
        exports = {}
        for name, package in packages.items():
            source = self.repository(name, package)
            story(source)
            out = self.work / f"export-{name}"
            counts = source.call("export", {"to": str(out)})["result"]
            doc = check_export(self, self.schemas, out)
            self.assertEqual(counts, {"changes": 5, "proposals": 4})
            exports[name] = (out, doc)
            source.call("export", {"to": str(out)}, expect="refused")
        stories = {name: without_ids(doc) for name, (_, doc) in exports.items()}
        for name, package in packages.items():
            for origin, (out, doc) in exports.items():
                with self.subTest(origin=origin, to=name):
                    target = self.repository(name, package)
                    imported = target.call("import", {"from": str(out)})["result"]
                    self.assertEqual((imported["changes"], imported["proposals"]), (5, 4))
                    self.assertEqual(
                        set(imported["ids"]), {c["id"] for c in doc["changes"]} | {p["id"] for p in doc["proposals"]}
                    )
                    target.call("import", {"from": str(out)}, expect="refused")
                    again = self.work / f"again-{origin}-{name}"
                    target.call("export", {"to": str(again)})
                    redone = check_export(self, self.schemas, again)
                    self.assertEqual(without_ids(redone), stories[origin])
                    # The latest state reads the same after the move.
                    paths = {"paths": ["suite.md", "glossary.md", "rules", "theme"]}
                    self.assertEqual(contents(target.call("read", paths)["result"]["files"])["theme/logo.bin"], PICTURE)
                    # And work carries on: the proposal still open when it moved can be withdrawn there.
                    pid = imported["ids"][doc["proposals"][2]["id"]]
                    target.call("withdraw", {"proposal": pid, "by": SAM, "why": "Made again after the move."})
        if len(stories) > 1:
            first, *rest = stories.values()
            for other in rest:
                self.assertEqual(
                    [(c["why"], c["files"], c["parents"]) for c in other["changes"]],
                    [(c["why"], c["files"], c["parents"]) for c in first["changes"]],
                    "two adapters given the same story record the same history",
                )

    def test_purge_when_offered(self):
        """Purging rules 1 to 5, for each adapter that lists the optional `purge` (M2-09.T2, T3)."""
        secret = "the riverside office closes next spring"
        for name, package in self.packages().items():
            declaration = json.loads((package / "repository.json").read_text(encoding="utf-8"))
            if "purge" not in declaration["operations"]:
                continue
            with self.subTest(adapter=name):
                adapter = self.repository(name, package)
                story(adapter)
                adapter.call("record", {"by": SAM, "why": f"Note that {secret}.", "files": [
                    text("ideas/plan.md", f"# Plan\n\nWe heard {secret}.\n"),
                    text(f"ideas/{secret.replace(' ', '-')}.md", "# Moves\n"),
                ]})  # fmt: skip
                base = adapter.call("history", {"limit": 1})["result"]["changes"][0]["id"]
                adapter.call(
                    "record", {"by": SAM, "why": "Shorten the plan.", "files": [text("ideas/plan.md", "# Plan\n")]}
                )
                proposal = adapter.call(
                    "propose", {"by": SAM, "why": "Say it again.", "files": [text("ideas/again.md", f"{secret}\n")]}
                )["result"]["proposal"]
                adapter.call("withdraw", {"proposal": proposal, "by": SAM, "why": f"Because {secret}."})
                before = adapter.call("history", {})["result"]["changes"]
                adapter.call("purge", {"texts": [secret], "by": SAM, "gate": "approve-suite-change", "change": "0001", "base": base}, expect="refused")  # fmt: skip

                tip = before[0]["id"]
                texts = [secret, secret.replace(" ", "-")]
                result = adapter.call(
                    "purge", {"texts": texts, "by": SAM, "gate": "approve-suite-change", "change": "0001", "base": tip}
                )["result"]
                self.assertGreaterEqual(result["found"]["changes"], 1)
                self.assertEqual(result["found"]["files"], ["ideas/purged.md"])
                self.assertGreaterEqual(result["found"]["proposals"], 1)
                self.assertGreaterEqual(result["found"]["paths"], 1)
                self.assertNotIn(secret, json.dumps(result))

                # Rule 4: every change is kept, with its actor, time and order.
                after = adapter.call("history", {})["result"]["changes"]
                self.assertEqual([(c["by"], c["time"]) for c in after], [(c["by"], c["time"]) for c in before])
                self.assertIn("Note that [purged].", [c["why"] for c in after])
                # Rule 1: nothing kept gives the text back, at any point, in any proposal or export.
                for change in after:
                    paths = [f["path"] for f in change["files"] if f["action"] == "write"]
                    if paths:
                        read = adapter.call("read", {"paths": paths, "at": change["id"]})["result"]
                        for data in contents(read["files"]).values():
                            self.assertNotIn(secret.encode(), data)
                self.assertIn("ideas/purged.md", [f["path"] for c in after for f in c["files"]])
                out = self.work / f"purged-{name}"
                adapter.call("export", {"to": str(out)})
                check_export(self, self.schemas, out)
                for file in [out / "history.json", *(out / "files").iterdir()]:
                    self.assertNotIn(secret.encode(), file.read_bytes(), file.name)
                    self.assertNotIn(secret.replace(" ", "-").encode(), file.read_bytes(), file.name)
                self.assertEqual(len(json.loads((out / "history.json").read_text(encoding="utf-8"))["proposals"]), 5)


if __name__ == "__main__":
    unittest.main()
