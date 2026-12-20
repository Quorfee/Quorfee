# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""A test-only repository adapter: a plain folder with an append-only change log (M2-07.V1, ADR 0010).

It meets the repository capability (contracts/capabilities/repository, repository/1) with no version control at all,
so the capability's contract tests can show that a suite moves between two quite different adapters and keeps its
history. Never offered to owners: it lives with the conformance tests, not with the reference adapters.

The accepted state is the folder's own files. Everything else is under `.history/` in the folder:

  - `log.jsonl`: one line per recorded change, appended and never rewritten: its id, parents, who, when, why, the
    paths it wrote (with their content's SHA-256) or removed, and its acceptance, if it came from a proposal;
  - `proposals.jsonl`: one line per step on a proposal (proposed, accepted, withdrawn), appended the same way;
  - `files/<sha256>`: each content written, once.

One process per operation (ADR 0003): a JSON request on standard input, a JSON response on standard output, run in
the repository's folder. Standard library only.
"""

from __future__ import annotations

import base64
import hashlib
import json
import shutil
import sys
from datetime import datetime, timezone
from pathlib import Path

STORE = ".history"


class Refused(Exception):
    pass


class NeedsChoice(Exception):
    def __init__(self, informers: list[dict]):
        super().__init__(informers[0]["summary"])
        self.informers = informers


def now() -> str:
    return datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


class Folder:
    def __init__(self, root: Path):
        self.root = root
        self.store = root / STORE

    def lines(self, name: str) -> list[dict]:
        path = self.store / name
        if not path.exists():
            return []
        return [json.loads(line) for line in path.read_text(encoding="utf-8").splitlines() if line]

    def append(self, name: str, entry: dict) -> None:
        (self.store / "files").mkdir(parents=True, exist_ok=True)
        with open(self.store / name, "a", encoding="utf-8", newline="\n") as f:
            f.write(json.dumps(entry, ensure_ascii=False, sort_keys=True) + "\n")

    def keep(self, data: bytes) -> str:
        digest = hashlib.sha256(data).hexdigest()
        (self.store / "files").mkdir(parents=True, exist_ok=True)
        target = self.store / "files" / digest
        if not target.exists():
            target.write_bytes(data)
        return digest

    def content(self, digest: str) -> bytes:
        return (self.store / "files" / digest).read_bytes()

    def changes(self) -> list[dict]:
        return self.lines("log.jsonl")

    def tip(self) -> str | None:
        log = self.changes()
        return log[-1]["id"] if log else None

    def state_at(self, point: str) -> dict[str, str]:
        """Every path and its content's hash, as the files were at a point."""
        state: dict[str, str] = {}
        for change in self.changes():
            for f in change["files"]:
                if f["action"] == "remove":
                    state.pop(f["path"], None)
                else:
                    state[f["path"]] = f["sha256"]
            if change["id"] == point:
                return state
        raise Refused(f"{point} isn't a point in this repository's history.")

    def proposals(self) -> dict[str, dict]:
        found: dict[str, dict] = {}
        for step in self.lines("proposals.jsonl"):
            if step["step"] == "proposed":
                found[step["proposal"]["id"]] = {**step["proposal"], "state": "open"}
            elif step["step"] == "accepted":
                found[step["id"]]["state"] = "accepted"
            elif step["step"] == "withdrawn":
                found[step["id"]]["state"] = "withdrawn"
                found[step["id"]]["withdrawn"] = step["withdrawn"]
        return found


def data_of(change: dict) -> bytes:
    if change["encoding"] == "base64":
        return base64.b64decode(change["content"], validate=True)
    return change["content"].encode("utf-8")


def encode(data: bytes) -> dict:
    try:
        return {"encoding": "utf-8", "content": data.decode("utf-8")}
    except UnicodeDecodeError:
        return {"encoding": "base64", "content": base64.b64encode(data).decode("ascii")}


def check_path(path: str) -> None:
    parts = path.split("/")
    if path.startswith("/") or "\\" in path or any(p in ("", ".", "..") for p in parts) or parts[0] == STORE:
        raise Refused(f"{path} isn't a path from the repository's root.")


def stored(folder: Folder, files: list[dict]) -> list[dict]:
    out = []
    for f in files:
        check_path(f["path"])
        if f["action"] == "remove":
            out.append({"path": f["path"], "action": "remove"})
        else:
            out.append({"path": f["path"], "action": "write", "sha256": folder.keep(data_of(f))})
    return out


def apply(folder: Folder, files: list[dict]) -> None:
    """Brings the folder's own files to the accepted state after a change."""
    for f in files:
        target = folder.root / f["path"]
        if f["action"] == "remove":
            target.unlink(missing_ok=True)
        else:
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(folder.content(f["sha256"]))


def add_change(
    folder: Folder,
    by: dict,
    why: str,
    files: list[dict],
    when: str,
    accepted: dict | None = None,
    parents: list[str] | None = None,
) -> str:
    parent = folder.tip()
    cid = f"c{len(folder.changes()) + 1}"
    if parents is None:
        parents = [parent] if parent else []
    entry = {"id": cid, "parents": parents, "by": by, "time": when, "why": why, "files": files}
    if accepted:
        entry["accepted"] = accepted
    folder.append("log.jsonl", entry)
    apply(folder, files)
    return cid


def summary(change: dict) -> dict:
    return {**change, "files": [{"path": f["path"], "action": f["action"]} for f in change["files"]]}


def with_content(folder: Folder, files: list[dict]) -> list[dict]:
    return [
        f if f["action"] == "remove" else {"path": f["path"], "action": "write", **encode(folder.content(f["sha256"]))}
        for f in files
    ]


def op_read(folder: Folder, i: dict) -> dict:
    at = i.get("at") or folder.tip()
    if not at:
        raise Refused("Nothing has been recorded in this repository yet.")
    state = folder.state_at(at)
    files, missing = [], []
    for path in i["paths"]:
        check_path(path)
        listed = sorted(p for p in state if p == path or p.startswith(path + "/"))
        if not listed:
            missing.append(path)
        files += [{"path": p, **encode(folder.content(state[p]))} for p in listed]
    result = {"at": at, "files": files}
    if missing:
        result["missing"] = missing
    return result


def op_history(folder: Folder, i: dict) -> dict:
    log = folder.changes()
    if i.get("from"):
        ids = [c["id"] for c in log]
        if i["from"] not in ids:
            raise Refused(f"{i['from']} isn't a point in this repository's history.")
        log = log[: ids.index(i["from"]) + 1]
    path = i.get("path")
    found = [
        summary(c)
        for c in reversed(log)
        if not path or any(f["path"] == path or f["path"].startswith(path + "/") for f in c["files"])
    ]
    return {"changes": found[: i["limit"]] if i.get("limit") else found}


def op_record(folder: Folder, i: dict) -> dict:
    if i.get("base") and i["base"] != folder.tip():
        raise Refused("The accepted state has moved on since it was read, so this change was made from an old reading.")
    return {"point": add_change(folder, i["by"], i["why"], stored(folder, i["files"]), now())}


def op_propose(folder: Folder, i: dict) -> dict:
    base = i.get("base") or folder.tip()
    if not base:
        raise Refused("Nothing has been recorded yet, so there is nothing to propose a change to.")
    folder.state_at(base)
    pid = f"p{len(folder.proposals()) + 1}"
    proposal = {
        "id": pid,
        "by": i["by"],
        "time": now(),
        "why": i["why"],
        "base": base,
        "files": stored(folder, i["files"]),
    }
    folder.append("proposals.jsonl", {"step": "proposed", "proposal": proposal})
    return {"proposal": pid}


def op_proposals(folder: Folder, i: dict) -> dict:
    found = []
    for pid, p in folder.proposals().items():
        if (i.get("id") and pid != i["id"]) or (i.get("state") and p["state"] != i["state"]):
            continue
        shown = {k: v for k, v in p.items() if k != "files"}
        if i.get("id"):
            shown["files"] = with_content(folder, p["files"])
        found.append(shown)
    if i.get("id") and not found:
        raise Refused(f"There is no proposal {i['id']}.")
    return {"proposals": found}


def op_accept(folder: Folder, i: dict) -> dict:
    p = folder.proposals().get(i["proposal"])
    if p is None or p["state"] != "open":
        raise Refused(f"Proposal {i['proposal']} isn't open, so it can't be accepted.")
    since = folder.changes()
    ids = [c["id"] for c in since]
    later = {f["path"] for c in since[ids.index(p["base"]) + 1 :] for f in c["files"]}
    if later & {f["path"] for f in p["files"]}:
        raise NeedsChoice(
            [
                {
                    "summary": f"Proposal {i['proposal']} changes a file that was also changed since it was made.",
                    "options": [
                        {
                            "choice": "Withdraw it and propose it again",
                            "consequence": "It is made again from the accepted state as it is now.",
                        }
                    ],
                    "recommended": "Withdraw it and propose it again",
                }
            ]
        )
    acceptance = {"proposal": i["proposal"], "by": i["by"], "gate": i["gate"]}
    if i.get("change"):
        acceptance["change"] = i["change"]
    point = add_change(folder, p["by"], p["why"], p["files"], now(), acceptance)
    folder.append("proposals.jsonl", {"step": "accepted", "id": i["proposal"]})
    return {"point": point}


def op_withdraw(folder: Folder, i: dict) -> dict:
    p = folder.proposals().get(i["proposal"])
    if p is None or p["state"] != "open":
        raise Refused(f"Proposal {i['proposal']} isn't open, so it can't be withdrawn.")
    folder.append(
        "proposals.jsonl",
        {"step": "withdrawn", "id": i["proposal"], "withdrawn": {"by": i["by"], "time": now(), "why": i["why"]}},
    )
    return {"proposal": i["proposal"], "state": "withdrawn"}


def op_access(folder: Folder, i: dict) -> dict:
    if i.get("grant") or i.get("revoke"):
        raise NeedsChoice(
            [
                {
                    "summary": "A plain folder can't limit access: anyone who can reach it can read and change all of it.",
                    "options": [
                        {
                            "choice": "Control who can reach the folder",
                            "consequence": "Access is the machine's, outside Quorfee.",
                        }
                    ],
                    "recommended": "Control who can reach the folder",
                }
            ]
        )
    return {"granularity": "none", "grants": []}


def op_export(folder: Folder, i: dict) -> dict:
    out = Path(i["to"])
    if out.exists() and any(out.iterdir()):
        raise Refused(f"{out} isn't empty. Export writes into an empty folder.")
    (out / "files").mkdir(parents=True, exist_ok=True)
    changes = folder.changes()
    proposals = [{k: v for k, v in p.items()} for p in folder.proposals().values()]
    for item in changes + proposals:
        for f in item["files"]:
            if "sha256" in f:
                shutil.copyfile(folder.store / "files" / f["sha256"], out / "files" / f["sha256"])
    doc = {"format": "repository-history/1", "exported-at": now(), "changes": changes, "proposals": proposals}
    (out / "history.json").write_text(json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    return {"changes": len(changes), "proposals": len(proposals)}


def op_import(folder: Folder, i: dict) -> dict:
    source = Path(i["from"])
    doc = json.loads((source / "history.json").read_text(encoding="utf-8"))
    if doc.get("format") != "repository-history/1":
        raise Refused("That folder isn't in the neutral history format, repository-history/1.")
    if folder.changes():
        raise Refused("This repository already has history. Import builds a repository from nothing.")

    def keep(files: list[dict]) -> list[dict]:
        for f in files:
            check_path(f["path"])
            if "sha256" in f:
                data = (source / "files" / f["sha256"]).read_bytes()
                if folder.keep(data) != f["sha256"]:
                    raise Refused(f"files/{f['sha256']} doesn't match its hash, so the export is damaged.")
        return files

    # The log is one line, in the export's order, and each change keeps its parents. A history whose changes join (a
    # change with two parents) is replayed in that order, so reading at a change on a side line is only as exact as a
    # test-only adapter needs: each change's own files, and the latest state, are exact.
    ids: dict[str, str] = {}
    for change in doc["changes"]:
        parents = [ids[p] for p in change["parents"]]
        cid = add_change(
            folder, change["by"], change["why"], keep(change["files"]), change["time"], change.get("accepted"), parents
        )
        ids[change["id"]] = cid
    for p in doc["proposals"]:
        proposal = {k: v for k, v in p.items() if k not in ("state", "withdrawn")}
        proposal["base"] = ids[p["base"]]
        proposal["files"] = keep(p["files"])
        folder.append("proposals.jsonl", {"step": "proposed", "proposal": proposal})
        if p["state"] == "accepted":
            folder.append("proposals.jsonl", {"step": "accepted", "id": p["id"]})
        elif p["state"] == "withdrawn":
            folder.append("proposals.jsonl", {"step": "withdrawn", "id": p["id"], "withdrawn": p["withdrawn"]})
        ids[p["id"]] = p["id"]
    return {"changes": len(doc["changes"]), "proposals": len(doc["proposals"]), "ids": ids}


HANDLERS = {
    "read": op_read,
    "history": op_history,
    "record": op_record,
    "propose": op_propose,
    "proposals": op_proposals,
    "accept": op_accept,
    "withdraw": op_withdraw,
    "access": op_access,
    "export": op_export,
    "import": op_import,
}


def main() -> int:
    try:
        request = json.loads(sys.stdin.buffer.read().decode("utf-8"))
        if (
            request.get("protocol") != "1.0"
            or request.get("capability") != "repository"
            or request.get("operation") not in HANDLERS
        ):
            raise Refused("This adapter meets only the repository capability's operations, over protocol 1.0.")
        response = {
            "status": "done",
            "result": HANDLERS[request["operation"]](Folder(Path.cwd()), request.get("input") or {}),
            "informers": [],
        }
    except Refused as e:
        response = {"status": "refused", "result": {"reason": str(e)}, "informers": []}
    except NeedsChoice as e:
        response = {"status": "needs-choice", "result": {}, "informers": e.informers}
    except (json.JSONDecodeError, UnicodeDecodeError, OSError, KeyError, ValueError) as e:
        print(f"plain-folder adapter: {e}", file=sys.stderr)
        response = {"status": "failed", "result": {"reason": str(e)}, "informers": []}
    sys.stdout.write(json.dumps(response, ensure_ascii=False) + "\n")
    return 0


if __name__ == "__main__":
    sys.exit(main())
