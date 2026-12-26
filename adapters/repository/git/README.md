# Repository adapter: git

The reference adapter for the repository capability ([contract](../../../contracts/capabilities/repository/README.md), `repository/1`; [ADR 0010](../../../decisions/0010-repository-capability.md)). Feature M2-07, Task M2-07.T3; `purge` by M2-09.T3 (Quorfee/Quorfee#285).

It keeps a suite or app repository with git, on the owner's own machine: free, offline, and nothing to buy (M2-07.R2). It is a proof that the capability can be met by wrapping existing tooling, not a default: the core binds to the capability and never names git, and the capability's contract tests run it beside a test-only adapter with no version control at all (M2-07.V1).

| File | What it is |
|---|---|
| [`adapter.py`](adapter.py) | The adapter: one process per operation, as [ADR 0003](../../../decisions/0003-adapter-mechanism.md) decides. A JSON request on standard input, a JSON response on standard output, run in the repository's folder |
| [`repository.json`](repository.json) | Its declaration: the contract it meets, all ten operations and the optional `purge`, where it runs and its limits. The adapter manifest holds it from M4-03 on |
| [`test_adapter.py`](test_adapter.py) | Its own tests, of what only git shows. CI's Test job runs them |

The capability's contract tests, which live with Quorfee's other conformance tests, drive it through the contract alone; CI runs them against this adapter on Linux, and on each native target (Windows, macOS and Linux, x64 and Arm).

## Needs

Python 3.10 or later, standard library only, and git 2.28 or later (2020) on the `PATH`. It uses only long-standing plumbing commands, and `git init --initial-branch`.

```bash
echo '{"protocol":"1.0","capability":"repository","operation":"history","input":{}}' | python /path/to/adapter.py
```

## How the capability maps onto git

| Capability | git |
|---|---|
| The accepted state | The branch `HEAD` names. In a folder with no repository yet, `record`, `propose` and `import` make one, on `main` |
| A point | A commit id |
| A recorded change | A commit. Its message is the change's why, then trailers: `Quorfee-By:` holds the actor, as JSON. Its author is who made the change; its committer, who recorded it |
| A commit not made through Quorfee | Read as a person's change, named by its author, with its message as the why |
| A proposal | A commit on its base, under `refs/quorfee/proposals/<id>`, so it is shared with the repository but kept off the accepted branch. Ids are `p1`, `p2` and on |
| Accepting | A merge commit on the accepted branch, whose first parent is the accepted state and second the proposal. Its author is the proposer and its committer the person who accepted; `Quorfee-Accepted:` records them, the gate and the Change. The proposal moves to `refs/quorfee/accepted/<id>` |
| Withdrawing | A commit on top of the proposal recording who and why (`Quorfee-Withdrawn:`), under `refs/quorfee/withdrawn/<id>`. Nothing is deleted |
| `history` | The commits reachable from the accepted state, newest first. A proposal's own commit isn't listed: its merge is the recorded change |
| `access` | `none`: anyone who can reach the folder can read and change all of it. A grant or revoke stops with an informer |
| `export`, `import` | The neutral history format, `repository-history/1`. Import rebuilds the commits, with their actors, times and parents, and the proposals in their states |
| `purge` | Every commit, tree, blob and annotated tag reachable from the repository's refs is rewritten with each text replaced: `[purged]` in content and messages, `purged` in a file or folder name. Every branch, tag and `refs/quorfee/` ref moves to its rewritten commit, the checked-out files move with the accepted branch, and then the reflogs are expired and unreachable objects pruned, so nothing in `.git` gives a text back. Remote-tracking refs are removed, and each remote is named as unreached |

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them:

1. **Python, standard library only.** Quorfee's own tooling outside the core is Python, an adapter may be in any language (ADR 0003), and having no dependencies means nothing to install or lock beyond git itself.
2. **Plumbing, a private index and none of the owner's settings.** Commits are built with `hash-object`, `update-index`, `write-tree` and `commit-tree`, in an index of the adapter's own, never the owner's. git's system and global settings are switched off for every command, and commits are never signed, so an owner's aliases, hooks, signing or line-ending settings can't change what is recorded. The bytes recorded are the bytes given (contract rule 3).
3. **The owner's own files are moved on, never overwritten.** When the accepted branch is checked out, a change moves the checked-out files with it where nobody has edited them. A file the owner has edited and not recorded is left as it is, and git shows the owner the difference. Where the files can't be moved, because the owner edited one or Quorfee already wrote what it recorded into the folder, they are all left as they are and only git's index follows the accepted state, so git shows just the files that differ from it; anything staged and not recorded is unstaged, its content untouched (M2-07.T4).
4. **The accepted state is whatever branch `HEAD` names**, not a fixed name, so an existing repository on another branch name works as it is.
5. **A proposal that touches a file changed since its base is not accepted**, even where git could merge the lines: the contract's rule 5 says so, and a merge of lines nobody reviewed together would pass a gate that saw neither. The response is `needs-choice`, with an informer. Otherwise the proposal's files are written onto the accepted state as it is now.
6. **Actors and acceptances travel in trailers, as JSON.** git names an author and a committer, not an AI role with its provider and model, nor a gate. Trailers keep them in the commit itself, so they are shared, exported and survive a copy of the repository. The author name is still readable to git's own tools: a person's name, or `role (provider, model)`.
7. **`history-alterable` is `true`.** Anyone with the folder can rewrite git's history, so the decision log's hash chain, not the repository, is what shows tampering (contract, "Limits and informers").
8. **Files are kept byte for byte; file modes and links aren't.** Every file is recorded as a regular file with exactly the bytes given, line endings included. A commit made outside Quorfee with a link or an executable bit is read by its content; `largest-file-bytes` is 100 MB, past which git, and most hosts, handle files poorly.
9. **A purge rewrites every ref, not only the accepted branch** (M2-09.T3), since a proposal, a tag, a stash or another branch keeps the old commits, and with them the text, as long as it points at them. Only what held a text, and what comes after it, gets a new id; an object holding none keeps its own. A commit's or tag's signature can't sign the rewritten object, so it is dropped.
10. **Remote-tracking refs are removed by a purge, never rewritten.** Rewritten, they would say the remote's copy was purged, and a later push would find nothing to send. Removed, the next fetch shows the remote as it really is. Each remote is named in `unreached`, with what can be done: push everything again with `--force` and ask the hosting service to clear its caches, or replace the remote repository.
11. **A purge expires every reflog and prunes at once.** The one reflog that holds the owner's work is `git stash`'s, whose entries but the latest live only there, so its whole list is rewritten and put back in order, each message purged too.
12. **A purge passes the texts to git only on standard input**, never as an argument, so they never reach a process list or a log. A text is also matched in the form JSON gives it inside a trailer, so a withdrawal's reason is purged too.
13. **The adapter works in SHA-1 and SHA-256 repositories alike** (M2-09.T5). It never writes an object id it hasn't asked git for: the empty tree's id and the all-zero id come from the repository's own object format, and a tree's entries are read at its id's width. Quorfee's own repository is SHA-256.
14. **A purge renames a branch or tag whose name holds a text**, as a path is renamed, and a tag object's own name with it; ref names go to git on standard input. A name whose purged form is taken is not renamed, and is named in `unreached`. The repository's settings file, which keeps a branch's settings under its name, is purged the same way.
15. **A copy written another way is told, never purged.** The core finds forms and the adapter matches exactly (repository capability, purging rule 2), so a text found on another branch, wrapped differently from every form the core found, stays; the adapter counts what still holds the text's words with any white space between them and names it in `unreached`.
