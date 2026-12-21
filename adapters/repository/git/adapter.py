# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""The reference repository adapter: the repository capability (contracts/capabilities/repository, repository/1) met
by wrapping git, on the owner's own machine (M2-07.T3, ADR 0010).

One process per operation, as ADR 0003 decides: a JSON request on standard input, a JSON response on standard
output, run in the repository's folder. Standard error is a log. The exit code is 0 whenever a response was written.

How the capability maps onto git (README.md has the reasons):

  - The accepted state is the branch HEAD names; in a folder with no repository yet, `main`.
  - A recorded change is a commit. Its message is the change's why, then trailers: `Quorfee-By:` holds the actor as
    JSON, and `Quorfee-Accepted:` the acceptance, when it came from a proposal. A commit not made through Quorfee is
    read as a person's change, named by its author.
  - A proposal is a commit on its base, kept under refs/quorfee/proposals/<id>. Accepting it records a merge commit
    on the accepted branch, and moves its ref to refs/quorfee/accepted/<id>. Withdrawing it adds a commit recording
    who and why on top of it, under refs/quorfee/withdrawn/<id>.
  - Commits are made with git's plumbing and a private index, so the owner's own index and settings are never used.
    When the accepted branch is checked out, its working files are moved on with it where nobody has edited them.

Standard library only, and git on the PATH.
"""

from __future__ import annotations

import base64
import hashlib
import json
import os
import re
import subprocess
import sys
import tempfile
from datetime import datetime, timezone
from pathlib import Path

PROTOCOL = "1.0"
OPERATIONS = ("read", "history", "record", "propose", "proposals", "accept", "withdraw", "access", "export", "import")
STATES = {"open": "proposals", "accepted": "accepted", "withdrawn": "withdrawn"}
TRAILER = re.compile(r"^Quorfee-(By|Accepted|Proposal|Withdrawn): (.*)$")
EMPTY_TREE = "4b825dc642cb6eb9a060e54bf8d69288fbee4904"


class Refused(Exception):
    """The request is outside what the adapter can do, or no longer applies. The reason is in users' terms."""


class NeedsChoice(Exception):
    """The work stops for a choice: the informers say what it is and what the options are."""

    def __init__(self, informers: list[dict]):
        super().__init__(informers[0]["summary"])
        self.informers = informers


class Git:
    """git, run in one repository folder, with a fixed identity and none of the owner's settings."""

    def __init__(self, root: Path, scratch: Path):
        self.root = root
        self.scratch = scratch
        self.env = {
            **os.environ,
            "GIT_CONFIG_NOSYSTEM": "1",
            # A global settings file that doesn't exist, which git reads as none, on every operating system.
            "GIT_CONFIG_GLOBAL": str(scratch / "no-settings"),
            "GIT_TERMINAL_PROMPT": "0",
            "LC_ALL": "C",
        }

    def run(self, *args: str, data: bytes | None = None, env: dict | None = None, ok=(0,)) -> bytes:
        try:
            done = subprocess.run(
                ["git", *args],
                cwd=self.root,
                input=data,
                capture_output=True,
                env={**self.env, **(env or {})},
                check=False,
            )
        except FileNotFoundError:
            raise RuntimeError(
                "git isn't installed, or isn't on the PATH. Install git to keep the repository with it."
            ) from None
        if done.returncode not in ok:
            raise RuntimeError(f"git {' '.join(args[:2])} failed: {done.stderr.decode(errors='replace').strip()}")
        return done.stdout

    def text(self, *args: str, **kw) -> str:
        return self.run(*args, **kw).decode("utf-8").strip()

    def exists(self) -> bool:
        return (self.root / ".git").exists() and self.text("rev-parse", "--is-inside-work-tree", ok=(0, 128)) == "true"

    def ensure(self) -> None:
        if not self.exists():
            self.run("init", "--quiet", "--initial-branch=main")

    def branch(self) -> str:
        if not self.exists():
            return "refs/heads/main"
        return self.text("symbolic-ref", "HEAD")

    def resolve(self, ref: str) -> str | None:
        out = self.run("rev-parse", "--verify", "--quiet", f"{ref}^{{commit}}", ok=(0, 1, 128))
        return out.decode().strip() or None

    def tip(self) -> str | None:
        return self.resolve(self.branch()) if self.exists() else None

    def tree_of(self, commit: str | None) -> str:
        return self.text("rev-parse", f"{commit}^{{tree}}") if commit else EMPTY_TREE

    def write_tree(self, base_tree: str, files: list[dict]) -> str:
        """A new tree: base_tree with each file written or removed, built in a private index."""
        with tempfile.TemporaryDirectory(dir=self.scratch) as folder:
            env = {"GIT_INDEX_FILE": str(Path(folder) / "index")}
            self.run("read-tree", base_tree, env=env)
            for change in files:
                if change["action"] == "remove":
                    self.run("update-index", "--force-remove", "--", change["path"], env=env)
                    continue
                blob = self.text("hash-object", "-w", "--stdin", data=content_bytes(change))
                self.run("update-index", "--add", "--cacheinfo", f"100644,{blob},{change['path']}", env=env)
            return self.text("write-tree", env=env)

    def commit(
        self, tree: str, parents: list[str], message: str, by: dict, when: str, committer: dict | None = None
    ) -> str:
        """A commit whose author is who made the change, and whose committer is who recorded it: the one who
        accepted it, for an accepted proposal."""
        stamp = f"{int(parse_time(when).timestamp())} +0000"
        env = {
            "GIT_AUTHOR_NAME": actor_name(by),
            "GIT_AUTHOR_EMAIL": "quorfee@localhost",
            "GIT_AUTHOR_DATE": stamp,
            "GIT_COMMITTER_NAME": actor_name(committer or by),
            "GIT_COMMITTER_EMAIL": "quorfee@localhost",
            "GIT_COMMITTER_DATE": stamp,
        }
        args = ["commit-tree", "--no-gpg-sign", tree]
        for parent in parents:
            args += ["-p", parent]
        return self.text(*args, data=message.encode("utf-8"), env=env)

    def move_branch(self, new: str, old: str | None) -> None:
        """Moves the accepted branch to new, only if it is still at old, and brings the checked-out files along."""
        branch = self.branch()
        args = ["update-ref", branch, new] + ([old] if old else ["0" * 40])
        self.run(*args)
        if old and not self.is_bare():
            # Moves the index and working files from old to new where nobody has changed them. Where someone has,
            # or the caller already wrote what was recorded into the folder, the files are left as they are and only
            # the index follows the record, so the owner sees just the files that differ from it.
            try:
                self.run("read-tree", "-m", "-u", old, new)
            except RuntimeError:
                self.run("read-tree", new)
                self.run("update-index", "-q", "--refresh", ok=(0, 1))
        elif not self.is_bare():
            self.run("read-tree", "-u", "--reset", new, ok=(0, 128))

    def is_bare(self) -> bool:
        return self.text("rev-parse", "--is-bare-repository") == "true"


def actor_name(actor: dict) -> str:
    return actor["name"] if actor["kind"] == "person" else f"{actor['role']} ({actor['provider']}, {actor['model']})"


# --- Encoding -------------------------------------------------------------------------------------------------------


def content_bytes(change: dict) -> bytes:
    if change["encoding"] == "base64":
        return base64.b64decode(change["content"], validate=True)
    return change["content"].encode("utf-8")


def encode(data: bytes) -> dict:
    try:
        return {"encoding": "utf-8", "content": data.decode("utf-8")}
    except UnicodeDecodeError:
        return {"encoding": "base64", "content": base64.b64encode(data).decode("ascii")}


def now() -> str:
    return datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def parse_time(text: str) -> datetime:
    return datetime.strptime(text, "%Y-%m-%dT%H:%M:%SZ").replace(tzinfo=timezone.utc)


def message(why: str, **trailers) -> str:
    lines = [why.rstrip("\n"), ""]
    for key, value in trailers.items():
        if value is not None:
            lines.append(f"Quorfee-{key}: {json.dumps(value, ensure_ascii=False, separators=(',', ':'))}")
    return "\n".join(lines) + "\n"


def parse_message(text: str) -> tuple[str, dict]:
    """A commit message's why, and its Quorfee trailers, read from its last paragraph."""
    lines = text.rstrip("\n").split("\n")
    trailers: dict = {}
    while lines and (m := TRAILER.match(lines[-1])):
        try:
            trailers[m.group(1)] = json.loads(m.group(2))
        except json.JSONDecodeError:
            break
        lines.pop()
    why = "\n".join(lines).strip()
    return why or "(no message)", trailers


def check_path(path: str) -> None:
    parts = path.split("/")
    if path.startswith("/") or "\\" in path or any(p in ("", ".", "..") for p in parts) or parts[0] == ".git":
        raise Refused(f"{path} isn't a path from the repository's root.")


# --- Reading history ------------------------------------------------------------------------------------------------


def commit_info(git: Git, commit: str) -> dict:
    raw = git.text("show", "-s", "--format=%P%x00%an%x00%ct%x00%B", commit)
    parents, author, when, body = raw.split("\x00", 3)
    why, trailers = parse_message(body)
    by = trailers.get("By") or {"kind": "person", "name": author or "unknown"}
    info = {
        "id": commit,
        "parents": parents.split() if parents else [],
        "by": by,
        "time": datetime.fromtimestamp(int(when), timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "why": why,
    }
    if "Accepted" in trailers:
        info["accepted"] = trailers["Accepted"]
    return info


def touched(git: Git, commit: str, parents: list[str]) -> list[dict]:
    """The paths a commit wrote or removed, compared with its first parent."""
    against = parents[0] if parents else EMPTY_TREE
    out = git.run("diff-tree", "-r", "-z", "--no-renames", "--name-status", against, commit).decode("utf-8")
    fields = [f for f in out.split("\0") if f]
    files = []
    for status, path in zip(fields[0::2], fields[1::2], strict=True):
        files.append({"path": path, "action": "remove" if status == "D" else "write"})
    return sorted(files, key=lambda f: f["path"])


def changes(git: Git, start: str, path: str | None = None, limit: int | None = None) -> list[dict]:
    """The recorded changes reachable from start, newest first.

    A proposal's own commit is not a recorded change: accepting it records a merge commit, whose first parent is the
    accepted state it was merged into. So the proposal's commit is left out, and so is the merge's link to it. Paths
    are filtered here, not by git, whose history simplification would follow a merge into the proposal's commit.
    """
    infos = [commit_info(git, commit) for commit in git.text("rev-list", "--topo-order", start).split()]
    hidden = {info["parents"][1] for info in infos if "accepted" in info and len(info["parents"]) > 1}
    found = []
    for info in infos:
        if info["id"] in hidden:
            continue
        info["parents"] = [p for p in info["parents"] if p not in hidden]
        info["files"] = touched(git, info["id"], info["parents"])
        if path and not any(f["path"] == path or f["path"].startswith(path + "/") for f in info["files"]):
            continue
        found.append(info)
        if limit and len(found) == limit:
            break
    return found


def blob(git: Git, commit: str, path: str) -> bytes:
    return git.run("cat-file", "blob", f"{commit}:{path}")


def file_changes(git: Git, commit: str, parents: list[str]) -> list[dict]:
    out = []
    for f in touched(git, commit, parents):
        if f["action"] == "remove":
            out.append(f)
        else:
            out.append({"path": f["path"], "action": "write", **encode(blob(git, commit, f["path"]))})
    return out


def proposal_refs(git: Git) -> list[tuple[str, str, str]]:
    """Every proposal, as (id, state, ref), in the order they were made."""
    if not git.exists():
        return []
    out = git.text("for-each-ref", "--format=%(refname)", "refs/quorfee/")
    found = []
    for ref in out.split():
        parts = ref.split("/")
        state = next((s for s, folder in STATES.items() if folder == parts[2]), None)
        if state and len(parts) == 4:
            found.append((parts[3], state, ref))
    return sorted(found, key=lambda p: (len(p[0]), p[0]))


def proposal(git: Git, pid: str, state: str, ref: str, with_files: bool) -> dict:
    head = git.resolve(ref)
    withdrawn = None
    if state == "withdrawn":
        _, trailers = parse_message(git.text("show", "-s", "--format=%B", head))
        withdrawn = trailers.get("Withdrawn")
        head = git.text("rev-parse", f"{head}^")
    info = commit_info(git, head)
    result = {"id": pid, "by": info["by"], "time": info["time"], "why": info["why"], "base": info["parents"][0]}
    result["state"] = state
    if with_files:
        result["files"] = file_changes(git, head, info["parents"])
    if withdrawn:
        result["withdrawn"] = withdrawn
    return result


def find_proposal(git: Git, pid: str) -> tuple[str, str]:
    for found, state, ref in proposal_refs(git):
        if found == pid:
            return state, ref
    raise Refused(f"There is no proposal {pid}.")


# --- The operations -------------------------------------------------------------------------------------------------


def op_read(git: Git, i: dict) -> dict:
    at = i.get("at") or git.tip()
    if not at:
        raise Refused("Nothing has been recorded in this repository yet.")
    if i.get("at") and not git.resolve(i["at"]):
        raise Refused(f"{i['at']} isn't a point in this repository's history.")
    files, missing = [], []
    for path in i["paths"]:
        check_path(path)
        listed = git.run("ls-tree", "-r", "--name-only", "-z", at, "--", path).decode("utf-8").split("\0")
        listed = [p for p in listed if p and (p == path or p.startswith(path + "/"))]
        if not listed:
            missing.append(path)
        for p in listed:
            files.append({"path": p, **encode(blob(git, at, p))})
    result = {"at": at, "files": files}
    if missing:
        result["missing"] = missing
    return result


def op_history(git: Git, i: dict) -> dict:
    start = i.get("from") or git.tip()
    if not start:
        return {"changes": []}
    if i.get("path"):
        check_path(i["path"])
    return {"changes": changes(git, start, i.get("path"), i.get("limit"))}


def op_record(git: Git, i: dict) -> dict:
    git.ensure()
    for f in i["files"]:
        check_path(f["path"])
    old = git.tip()
    if i.get("base") and i["base"] != old:
        raise Refused("The accepted state has moved on since it was read, so this change was made from an old reading.")
    tree = git.write_tree(git.tree_of(old), i["files"])
    commit = git.commit(tree, [old] if old else [], message(i["why"], By=i["by"]), i["by"], now())
    git.move_branch(commit, old)
    return {"point": commit}


def op_propose(git: Git, i: dict) -> dict:
    git.ensure()
    for f in i["files"]:
        check_path(f["path"])
    base = i.get("base") or git.tip()
    if not base:
        raise Refused("Nothing has been recorded yet, so there is nothing to propose a change to.")
    if not git.resolve(base):
        raise Refused(f"{base} isn't a point in this repository's history.")
    pid = f"p{len(proposal_refs(git)) + 1}"
    tree = git.write_tree(git.tree_of(base), i["files"])
    commit = git.commit(tree, [base], message(i["why"], By=i["by"], Proposal=pid), i["by"], now())
    git.run("update-ref", f"refs/quorfee/proposals/{pid}", commit, "0" * 40)
    return {"proposal": pid}


def op_proposals(git: Git, i: dict) -> dict:
    found = []
    for pid, state, ref in proposal_refs(git):
        if i.get("id") and pid != i["id"]:
            continue
        if i.get("state") and state != i["state"]:
            continue
        found.append(proposal(git, pid, state, ref, with_files=bool(i.get("id"))))
    if i.get("id") and not found:
        raise Refused(f"There is no proposal {i['id']}.")
    return {"proposals": found}


def op_accept(git: Git, i: dict) -> dict:
    state, ref = find_proposal(git, i["proposal"])
    if state != "open":
        raise Refused(f"Proposal {i['proposal']} is {state}, so it can't be accepted.")
    head = git.resolve(ref)
    info = commit_info(git, head)
    old = git.tip()
    base = info["parents"][0]
    if old == base:
        tree = git.tree_of(head)
    else:
        # Contract rule 5: a proposal that touches a file the accepted state changed since its base no longer applies,
        # even where git could merge the lines. Otherwise its files are written onto the accepted state as it is now.
        since = git.run("diff-tree", "-r", "-z", "--no-renames", "--name-only", base, old).decode("utf-8")
        mine = touched(git, head, [base])
        if {p for p in since.split("\0") if p} & {f["path"] for f in mine}:
            raise NeedsChoice([conflict_informer(i["proposal"])])
        tree = git.write_tree(git.tree_of(old), file_changes(git, head, [base]))
    acceptance = {"proposal": i["proposal"], "by": i["by"], "gate": i["gate"]}
    if i.get("change"):
        acceptance["change"] = i["change"]
    text = message(info["why"], By=info["by"], Accepted=acceptance)
    commit = git.commit(tree, [old, head], text, info["by"], now(), committer=i["by"])
    git.move_branch(commit, old)
    git.run("update-ref", f"refs/quorfee/accepted/{i['proposal']}", head, "0" * 40)
    git.run("update-ref", "-d", ref, head)
    return {"point": commit}


def conflict_informer(pid: str) -> dict:
    return {
        "summary": f"Proposal {pid} changes a file that was also changed since it was made, so it can't be accepted as it is.",
        "options": [
            {
                "choice": "Withdraw it and propose it again",
                "consequence": "It is made again from the accepted state as it is now.",
            },
            {
                "choice": "Accept the later change and drop this one",
                "consequence": "The proposal is withdrawn, keeping its record.",
            },
        ],
        "recommended": "Withdraw it and propose it again",
    }


def op_withdraw(git: Git, i: dict) -> dict:
    state, ref = find_proposal(git, i["proposal"])
    if state != "open":
        raise Refused(f"Proposal {i['proposal']} is {state}, so it can't be withdrawn.")
    head = git.resolve(ref)
    record = {"by": i["by"], "time": now(), "why": i["why"]}
    marker = git.commit(git.tree_of(head), [head], message("Withdrawn.", Withdrawn=record), i["by"], record["time"])
    git.run("update-ref", f"refs/quorfee/withdrawn/{i['proposal']}", marker, "0" * 40)
    git.run("update-ref", "-d", ref, head)
    return {"proposal": i["proposal"], "state": "withdrawn"}


def op_access(git: Git, i: dict) -> dict:
    if i.get("grant") or i.get("revoke"):
        raise NeedsChoice(
            [
                {
                    "summary": "This repository can't limit access: anyone who can reach its folder can read and change all of it.",
                    "options": [
                        {
                            "choice": "Control who can reach the folder",
                            "consequence": "Access is the machine's and the folder's, outside Quorfee.",
                        },
                        {
                            "choice": "Choose a repository adapter that grants access",
                            "consequence": "A suite-level Change that moves the whole history; it may be hosted or paid.",
                        },
                    ],
                    "recommended": "Control who can reach the folder",
                }
            ]
        )
    return {"granularity": "none", "grants": []}


def op_export(git: Git, i: dict) -> dict:
    out = Path(i["to"])
    if out.exists() and any(out.iterdir()):
        raise Refused(f"{out} isn't empty. Export writes into an empty folder.")
    (out / "files").mkdir(parents=True, exist_ok=True)
    tip = git.tip()
    listed = list(reversed(changes(git, tip))) if tip else []
    exported = []
    for change in listed:
        stored = []
        for f in change["files"]:
            if f["action"] == "remove":
                stored.append(f)
                continue
            data = blob(git, change["id"], f["path"])
            digest = hashlib.sha256(data).hexdigest()
            (out / "files" / digest).write_bytes(data)
            stored.append({"path": f["path"], "action": "write", "sha256": digest})
        exported.append({**change, "files": stored})
    proposals = []
    for pid, state, ref in proposal_refs(git):
        p = proposal(git, pid, state, ref, with_files=True)
        stored = []
        for f in p["files"]:
            if f["action"] == "remove":
                stored.append(f)
                continue
            data = content_bytes(f)
            digest = hashlib.sha256(data).hexdigest()
            (out / "files" / digest).write_bytes(data)
            stored.append({"path": f["path"], "action": "write", "sha256": digest})
        proposals.append({**p, "files": stored})
    doc = {"format": "repository-history/1", "exported-at": now(), "changes": exported, "proposals": proposals}
    (out / "history.json").write_text(json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    return {"changes": len(exported), "proposals": len(proposals)}


def op_import(git: Git, i: dict) -> dict:
    source = Path(i["from"])
    doc = json.loads((source / "history.json").read_text(encoding="utf-8"))
    if doc.get("format") != "repository-history/1":
        raise Refused("That folder isn't in the neutral history format this adapter reads, repository-history/1.")
    if git.exists() and git.tip():
        raise Refused("This repository already has history. Import builds a repository from nothing.")
    git.ensure()

    def files_of(item: dict) -> list[dict]:
        out = []
        for f in item["files"]:
            check_path(f["path"])
            if f["action"] == "remove":
                out.append(f)
                continue
            data = (source / "files" / f["sha256"]).read_bytes()
            if hashlib.sha256(data).hexdigest() != f["sha256"]:
                raise Refused(f"files/{f['sha256']} doesn't match its hash, so the export is damaged.")
            out.append(
                {"path": f["path"], "action": "write", "encoding": "base64", "content": base64.b64encode(data).decode()}
            )
        return out

    ids: dict[str, str] = {}
    for change in doc["changes"]:
        parents = [ids[p] for p in change["parents"]]
        tree = git.write_tree(git.tree_of(parents[0] if parents else None), files_of(change))
        text = message(change["why"], By=change["by"], Accepted=change.get("accepted"))
        accepted_by = (change.get("accepted") or {}).get("by")
        ids[change["id"]] = git.commit(tree, parents, text, change["by"], change["time"], committer=accepted_by)
    heads = set(ids.values()) - {ids[p] for c in doc["changes"] for p in c["parents"]}
    if len(heads) > 1:
        raise Refused("The export's history has more than one latest change, so there is no telling which is accepted.")
    if heads:
        git.move_branch(heads.pop(), None)
    for p in doc["proposals"]:
        base = ids[p["base"]]
        tree = git.write_tree(git.tree_of(base), files_of(p))
        commit = git.commit(tree, [base], message(p["why"], By=p["by"], Proposal=p["id"]), p["by"], p["time"])
        if p["state"] == "withdrawn":
            w = p["withdrawn"]
            commit = git.commit(git.tree_of(commit), [commit], message("Withdrawn.", Withdrawn=w), w["by"], w["time"])
        git.run("update-ref", f"refs/quorfee/{STATES[p['state']]}/{p['id']}", commit, "0" * 40)
        ids[p["id"]] = p["id"]
    informers = [
        {
            "summary": "Access isn't carried by an export: anyone who can reach this repository's folder can read and change it.",
            "options": [
                {
                    "choice": "Control who can reach the folder",
                    "consequence": "Access is the machine's, outside Quorfee.",
                }
            ],
            "recommended": "Control who can reach the folder",
        }
    ]
    return {"changes": len(doc["changes"]), "proposals": len(doc["proposals"]), "ids": ids}, informers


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


def handle(request: dict, root: Path) -> dict:
    if request.get("protocol") != PROTOCOL:
        return {"status": "refused", "result": {"reason": f"This adapter speaks protocol {PROTOCOL}."}, "informers": []}
    if request.get("capability") != "repository" or request.get("operation") not in HANDLERS:
        return {
            "status": "refused",
            "result": {"reason": "This adapter meets only the repository capability's operations."},
            "informers": [],
        }
    try:
        with tempfile.TemporaryDirectory(prefix="quorfee-git-") as scratch:
            result = HANDLERS[request["operation"]](Git(root, Path(scratch)), request.get("input") or {})
        informers: list = []
        if isinstance(result, tuple):
            result, informers = result
        return {"status": "done", "result": result, "informers": informers}
    except Refused as e:
        return {"status": "refused", "result": {"reason": str(e)}, "informers": []}
    except NeedsChoice as e:
        return {"status": "needs-choice", "result": {}, "informers": e.informers}
    except (RuntimeError, OSError, KeyError, ValueError) as e:
        print(f"repository adapter: {e}", file=sys.stderr)
        return {"status": "failed", "result": {"reason": str(e)}, "informers": []}


def main() -> int:
    try:
        request = json.loads(sys.stdin.buffer.read().decode("utf-8"))
    except (json.JSONDecodeError, UnicodeDecodeError) as e:
        response = {"status": "refused", "result": {"reason": f"The request isn't JSON: {e}"}, "informers": []}
    else:
        response = handle(request, Path.cwd())
    sys.stdout.write(json.dumps(response, ensure_ascii=False) + "\n")
    return 0


if __name__ == "__main__":
    sys.exit(main())
