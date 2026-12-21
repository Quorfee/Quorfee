# The repository capability (`repository/1`, `repository-history/1`)

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M2-07 / M2-07.T1 (Quorfee/Quorfee#107)
- **Implements:** [M2-07.R1](../../../backlog/features/M2-07.md#m2-07r1-the-repository-is-a-capability-chosen-through-an-adapter), and the reading of earlier suite versions that [M2-07.R3](../../../backlog/features/M2-07.md#m2-07r3-an-app-repository-inherits-a-pinned-copy-and-stands-alone) needs. M2-07.T2 builds the core's side, and M2-07.T3 the reference adapter. The optional `purge` operation implements the last criterion of [M2-09.R1](../../../backlog/features/M2-09.md#m2-09r1-revealed-information-can-be-purged-from-everything-the-suite-holds-history-included) (M2-09.T1).
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Decided by:** [ADR 0010](../../../decisions/0010-repository-capability.md) (the operations, limits and the neutral history format), [ADR 0013](../../../decisions/0013-purging-recorded-history.md) (the optional `purge` operation, superseding ADR 0010 in part), used through [ADR 0003](../../../decisions/0003-adapter-mechanism.md)'s adapter protocol
- **Schemas:** [`repository.schema.json`](repository.schema.json) for what an adapter declares, and for each operation's input and result; [`history.schema.json`](history.schema.json) for the neutral history format's index (JSON Schema, draft 2020-12). **Worked examples:** [`examples/`](examples/)

To Quorfee, a repository is anything that can ([SUITE_REPOSITORY.md](../../../SUITE_REPOSITORY.md)):

1. store files and keep a full history of every change: what changed, who changed it and why;
2. be shared with the team, human and AI, with access the owner controls;
3. hold a proposed change apart until it passes its gate;
4. be copied in full by its owner at any time, history included.

This contract is those four abilities written as operations. The owner's profile binds the `repository` capability to one adapter, and the core binds to this contract, never to a version control system or hosting service (M2-07.R1). Any adapter that meets it can be swapped for any other, and a suite moves between them with its history through `export` and `import`.

## How it is used

Through the adapter protocol ([ADR 0003](../../../decisions/0003-adapter-mechanism.md), decision 2): one process per operation, a JSON request on standard input and a JSON response on standard output.

- **Request:** `{ "protocol": "1.0", "capability": "repository", "operation": "<operation>", "input": { ... } }`
- **Response:** `{ "status": "done" | "needs-choice" | "refused" | "failed", "result": { ... }, "informers": [ ... ] }`

This contract says what goes in `input` and, when the status is `done`, in `result`, for each operation: `$defs/inputs/<operation>` and `$defs/results/<operation>` in [`repository.schema.json`](repository.schema.json). The envelope's own schema is M4-03's, under `contracts/adapter/`, and an informer's fields are M3-09's; until they are written, the examples show both as ADR 0003 describes them.

## What an adapter declares

A repository adapter declares, in its manifest, what it offers. That declaration is the document [`repository.schema.json`](repository.schema.json) checks:

| Field | What it holds |
|---|---|
| `capability` | Always `repository` |
| `contract` | Always `repository/1` for this version of the contract |
| `operations` | Every operation the adapter offers: the ten below, and `purge` or any other optional operation, if it offers it |
| `runs` | `owner-machine` when the repository is kept on the owner's own machine, or `hosted` when a service keeps it. What it costs, and its terms, are in the adapter manifest's licence and terms ([ADR 0003](../../../decisions/0003-adapter-mechanism.md), decision 1) |
| `limits` | What it can't do, so the core can raise an informer before a gate or need is weakened (below) |
| `own-folders` | *Optional.* Folders at the repository's root where the adapter keeps its own data, such as a version control system's store. They are never the repository's files: the core leaves them out of what it records, and out of its scan for secrets and live data |
| `package` | *Optional, interim.* Who the adapter is and how its program is started, until the adapter manifest holds it (below) |

The manifest itself is M4-03's. Until it is written, a repository adapter keeps this declaration as `repository.json` at its package's root.

### Until the adapter manifest: `package`

Until M4-03, quorfee finds repository adapters in an `adapters` folder beside its executable, each in a folder of its own inside that folder's `repository` folder, as it finds the bundle in a `bundle` folder (the owner's choice, 20 December 2026, on M2-07.T4). An adapter found there carries `package` in its declaration:

| Field | What it holds |
|---|---|
| `id` | The adapter's id, `<publisher>/<name>`, which the profile's binding names ([profile contract](../../profile/README.md)) |
| `name` | Its name in plain words, as the owner is shown it |
| `free` | Whether it, and what it wraps, cost nothing to buy or subscribe to. With `runs: owner-machine`, it is what `quorfee init` proposes when the owner states no preference (M2-07.R2) |
| `run` | Ways to start its program, tried in order until one starts, each a program and its arguments. An argument that starts with `./` is a file in the package, passed as its full path. Several ways let one package start on every operating system, where the same runtime goes by different names |

The adapter manifest (M4-03) replaces `package`: its id, name, licence and terms, and the command that runs the program, with the runtime it needs, pinned ([ADR 0003](../../../decisions/0003-adapter-mechanism.md), decision 1). A declaration with `package` stays valid until then.

## Words used below

- **The accepted state** is the files as they are once every accepted change is in. A proposal is held apart from it until it is accepted.
- **A point** is the id an adapter gives a recorded change. It is opaque: the core never reads meaning into it, and never writes it into a file Quorfee keeps (rule 2).
- **An actor** is who made, proposed, accepted or withdrew something: a person as the profile names them (`{"kind": "person", "name": ...}`), or an AI role with its provider and model (`{"kind": "ai-role", "role": ..., "provider": ..., "model": ...}`, [ADR 0007](../../../decisions/0007-ai-provider-abstraction.md)). The adapter maps an actor onto whatever identity its technology records, and gives back the same actor in `history`.
- **A path** is from the repository's root, with forward slashes, and no empty, `.` or `..` segment. A folder's path names every file under it.
- **A file change** writes a file with its whole new content, as `utf-8` text or `base64` bytes, or removes it.

## The operations

| Operation | Input | Result | Meets |
|---|---|---|---|
| `read` | `paths`: files or folders; `at`: a point, or the accepted state now | `at`: the point read; `files`: each file's path and content; `missing`: paths that weren't there | 1 |
| `history` | `path`: only changes that touched it; `from`: this point and before; `limit` | `changes`, newest first: each one's id, `parents`, `by`, `time`, `why`, the paths it wrote or removed, and `accepted` when it came from a proposal | 1 |
| `record` | `by`, `why`, `files`; `base`: the point the caller read from | `point`: the new change | 1 |
| `propose` | `by`, `why`, `files`; `base`: the point it is made from | `proposal`: its id | 3 |
| `proposals` | `state`: only those in it; or `id`: one proposal | `proposals`: each one's id, `by`, `time`, `why`, `base` and `state` (`open`, `accepted` or `withdrawn`), with its `files` when asked for by id | 3 |
| `accept` | `proposal`, `by`, `gate`: the responsibility whose gate passed; `change`: the Change record it went through | `point`: the change that brought it into the accepted state | 3 |
| `withdraw` | `proposal`, `by`, `why` | `proposal`, with `state` `withdrawn` | 3 |
| `access` | Nothing, to report access; or `grant` and `revoke`, each a list of who, what they can do (`read`, `propose`, `accept`) and, optionally, the path it is limited to | `granularity`, and every grant as it now is | 2 |
| `export` | `to`: an empty folder | How many changes and proposals were written there, in the neutral history format | 4 |
| `import` | `from`: a folder in the neutral history format | How many changes and proposals were built, and `ids`: each exported id mapped to the one this adapter gave it | 4, and swapping |
| `purge` *(optional)* | `texts`: what to remove; `by`, `gate`, `change`: the purge's Change; `base` | `point`: the latest point after it; `found`: how much held a text; `unreached`: places that may still hold one ([below](#purging-optional)) | M2-09 |

### Rules the schema can't express

M2-07.T2 relies on these, and the contract tests every adapter runs (M2-07.V1) check them:

1. **Nothing recorded is rewritten, except by `purge`.** `record` and `accept` add a change; neither alters nor removes one already recorded, and `withdraw` keeps the proposal's record ([ADR 0010](../../../decisions/0010-repository-capability.md)). The one exception is `purge`, for an adapter that offers it, once the purge's Change has passed its gate ([ADR 0013](../../../decisions/0013-purging-recorded-history.md)).
2. **Points and proposal ids are the adapter's.** The core passes them back as they came, and never stores one in a file Quorfee keeps. A suite version, a Change and a decision are found by what the files say, through `history` and `read`, so moving to another adapter, whose ids differ, breaks no file ([ADR 0009](../../../decisions/0009-suite-and-app-repository-layouts.md)).
3. **`read` at a point gives exactly the bytes recorded there.** Reading a point twice gives the same files.
4. **Changes follow their parents.** Every change but the first has at least one parent, and no change is its own ancestor.
5. **Accepting is the gate's, not the adapter's.** The core calls `accept` only once the gate for the named responsibility has passed. The adapter records who accepted, the gate and the Change; it never decides. A proposal that no longer applies to the accepted state, because the accepted state moved on and the two touch the same file, is not accepted: the response is `needs-choice`, with an informer.
6. **A `record` whose `base` is no longer the latest point is refused**, with the reason, so a change made from an old reading never quietly overwrites a newer one.
7. **Export, then import into any adapter, keeps the history.** The same changes in the same order, with the same parents, actors, times, whys and file contents, and the same proposals in the same states. Only the ids may differ, and `import` returns how they map.
8. **Access is the owner's.** `access` changes grants only when the owner asks, through the suite's own gate. Granting more than the adapter's granularity allows is never done quietly (below).
9. **Unknown fields are ignored** by a reader, so a later minor version can add optional fields. A new major version changes the format.

## Limits and informers

Every adapter declares its limits ([ADR 0010](../../../decisions/0010-repository-capability.md)):

| Limit | What it says |
|---|---|
| `access` | The finest granularity at which access can be granted: `none` (anyone who can reach the repository can do everything), `repository`, `folder` or `file` |
| `history-alterable` | `true` when someone with enough access to the technology could alter or remove recorded history outside Quorfee |
| `largest-file-bytes` | The largest file it handles well, or `null` for no limit it knows of |
| `binary-files` | Whether it keeps files that aren't text |
| `offline` | Whether every operation works with no network |

Where a limit means a gate or need can't be met as the profile asks, the adapter answers `needs-choice` with an informer that sets out the options, never `done` with the gate weakened (M2-07.R1). For example: a grant limited to one folder when access is all or nothing (the last of the [calls](examples/calls.json)); a file larger than it handles well; a binary asset it can't keep. The core checks the declared limits against the profile before it asks, and raises the same informer itself where it can.

`history-alterable` is not a reason to refuse an adapter. It tells the owner that the decision log's hash chain ([decision contract](../../decision/README.md)) is what shows tampering, not the repository.

## Hosting-service features are separate capabilities

Issue tracking, review discussions, enforcement of protected states by a hosting service, and a hosting service's own permissions are separate, optional capabilities, each with its own contract and adapters, written when a Feature needs one. Nothing in this contract depends on them, and a suite works with none of them: proposals and their acceptance are here, and planned work can live in `backlog/` as files ([ADR 0009](../../../decisions/0009-suite-and-app-repository-layouts.md)).

Each of them that holds text people write, such as issues, reviews or discussions, offers a purge of that text and its edit history in its own contract, or declares that it can't, so that the core can raise an informer for what is left (M2-09.R1, [ADR 0013](../../../decisions/0013-purging-recorded-history.md)).

## The neutral history format

So that the owner can take everything and leave, and a suite can move between repository adapters with its history (M2-07.V1), `export` and `import` use one format, checked by [`history.schema.json`](history.schema.json). An export is a folder:

| Path | Holds |
|---|---|
| `history.json` | `format` (`repository-history/1`), `exported-at`, every change oldest first, and every proposal in the order they were made |
| `files/<sha256>` | The content of each file a change or proposal wrote, once, named by the SHA-256 of its exact bytes |

A change lists the paths it wrote, each with the SHA-256 of its new content, and the paths it removed. A proposal lists its files the same way, whatever its state. A change that came from a proposal says so in `accepted`, so a proposal's acceptance has one home.

**Rules the schema can't express:**

1. Every change's parents come earlier in `changes`; only the first has none.
2. Ids are unique: each change's among the changes, each proposal's among the proposals.
3. Every `sha256` named has its file in `files/`, whose bytes hash to it, and `files/` holds nothing else.
4. Each `accepted.proposal` names an `accepted` proposal, and each `accepted` proposal is named by exactly one change. A proposal's `base` names a change.
5. Times never go backwards from a change to the next.

The access granted to people and AI roles is not exported: each technology identifies people its own way, so after an import the owner grants access again, and the importing adapter's response says so. An adapter may also offer its technology's own export as an extra, never instead of this one.

## Purging (optional)

Sometimes something is written into a suite that should never have been: a credential, someone's personal details, or confidential business news ([M2-09](../../../backlog/features/M2-09.md)). An adapter that can rewrite its history offers `purge`, an optional operation of this minor version, and lists it under `operations` ([ADR 0013](../../../decisions/0013-purging-recorded-history.md)). The core calls it only to apply a purge whose Change has passed its gate, and never for anything else.

Given `texts`, the adapter removes each of them from everything it keeps:

- every file's content, at every point, and in every proposal, whatever its state;
- every path at every point, renaming a file or folder whose name held one;
- every change's and proposal's `why`, and every withdrawal's;
- and anywhere its technology keeps an earlier copy of any of those, such as objects no longer reachable from the history, so that nothing it keeps can give a text back.

### Rules for `purge`

1. **A fixed placeholder takes each text's place**: `[purged]` in content and reasons, and `purged` in a path. Nobody chooses it, so it can't reveal anything either.
2. **Texts are matched exactly**, byte for byte as UTF-8, in text and in bytes alike. Finding every form a text was written in, such as across a line break, is the core's: it passes each exact form it finds as a text of its own.
3. **The texts go nowhere else.** The adapter never writes them to a file, a log, standard error or its result, and `found` and `unreached` never quote one.
4. **Everything else is kept**: every change, its parents, actor, time and order, and every proposal and its state, as rule 7 asks of an export. Only points and proposal ids may change, and since the core stores none (rule 2), no Quorfee file needs to change because of them. A path that a placeholder would make the same as another path is not purged: the response is `needs-choice`, with an informer.
5. **`base` is checked as for `record`** (rule 6). After a purge, points from before it may no longer be read, so the core reads again from `point`.
6. **What is out of reach is told.** `unreached` names each place the adapter knows may still hold a text, with what can be done: for example copies of a shared repository already taken, a hosting service's caches, or exports made before the purge. It is empty only when the adapter reached every copy it keeps or knows of. The core raises each as an informer, adds the places no adapter can know of, and never reports a purge that left a copy as a success (M2-09.R3).
7. **An adapter that can't rewrite its history doesn't offer `purge`.** Not listing it is its declaration that it can't. The core then purges the current files through `record`, and raises an informer naming the history as unreached, with the options (M2-09.V3).

How the core uses it, in M2-09.T2: once the purge's Change is approved, it records the current files with the texts already replaced, through `record`, then calls `purge` for the history. So `found.files` is usually empty, and an adapter that doesn't offer `purge` still leaves the current files clean. The Change, the log's `purged` steps and the texts the core adds are in the [change](../../change/README.md) and [decision](../../decision/README.md) contracts.

## Room for later operations

A later minor version of this contract may add another **optional operation**, as `purge` was added. An adapter that offers it lists it under `operations`, and the core calls only operations an adapter lists; for an adapter that doesn't, the core raises an informer instead.

## Worked examples

- [`declaration-local.json`](examples/declaration-local.json): an adapter that keeps the repository on the owner's own machine, works offline, can't limit access below the whole repository, and offers `purge`. The shape of the free, local option M2-07.R2 proposes to an owner with no preference.
- [`declaration-hosted.json`](examples/declaration-hosted.json): a hosted adapter that grants access per folder, needs a network and doesn't offer `purge`.
- [`calls.json`](examples/calls.json): a proposal made, listed, accepted, then seen in `history`; a file read at an earlier point; a grant on one folder that the local adapter can't meet, answered with `needs-choice`; and a purge of a sentence from two earlier changes and a proposal, which leaves copies taken before it.
- [`history/`](examples/history/): the neutral history format for a suite with two changes, one of them an accepted proposal, and a withdrawn proposal.

The people, providers, ids and files in them are illustrative, and the declarations are not real adapters.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../../CONSISTENCY.md)):

1. **One schema for the declaration and the operations' messages.** They are one contract, met together, so `$defs` holds every operation's input and result beside the declaration, and the shared shapes (actor, path, file change) are written once.
2. **The declaration is the adapter's, kept in its manifest.** Until M4-03 writes the manifest, it is `repository.json` at the adapter package's root, so M2-07.T3 and the test-only adapter have somewhere to put it.
3. **Capability schemas aren't in a bundle's `formats`.** The bundle builder and the core list `contracts/<kind>/<kind>.schema.json` only ([bundle contract](../../bundle/README.md)). A capability's version is matched between the profile's binding and the adapter's declaration instead ([ADR 0003](../../../decisions/0003-adapter-mechanism.md), decision 4), and these schemas still travel in the bundle as files.
4. **Ids stay the adapter's, and Quorfee's files never hold one** (rule 2). It is what lets a suite move between adapters, and leaves room for M2-09's purge, without any file being rewritten.
5. **Whole files, not differences.** A change carries each file's whole new content, and the neutral format stores each content once by its hash. Any technology can produce and take that; a difference format would tie the contract to one way of comparing files.
6. **A proposal's acceptance has one home:** the change's `accepted`, in `history` and in the neutral format. A proposal's state says only `accepted`.
7. **Access is not exported** (above): identities don't carry across technologies, and an import that quietly granted access would weaken the owner's control.
8. **`runs` says where, not what it costs.** Cost and terms are the adapter manifest's licence and terms. Together they let M2-07.R2 find a free option on the owner's own machine.
9. **The adapter names its own folders** (`own-folders`), so the core never has to know where a technology keeps its store, yet never records or scans it as the suite's files (M2-07.T4, replacing M2-07.T2's interim rule that the scan skips folders whose names start with a dot; that rule now applies only when no adapter is installed to ask).
10. **`package` is interim, and says no more than quorfee needs to find and start an adapter** (M2-07.T4): the owner chose to ship repository adapters beside quorfee until M4-03, which is a stopgap list for this one capability, overriding for the repository alone the interview's "no stopgap list of adapters" (the owner's choice of 18 December 2026, Quorfee/Quorfee#272). Its `free` is a yes or no, enough to propose the free, local option; licence and terms come with the manifest.
11. **`purge` is optional, not required** ([ADR 0013](../../../decisions/0013-purging-recorded-history.md), M2-09.T1): some technologies can't rewrite history, and an adapter for one must still be usable, with an informer, rather than refused. Adding it is a minor version, so every declaration already written stays valid.
12. **`purge` takes the texts, not the places**: the adapter searches everything it keeps, so a copy the core didn't know of, such as a proposal withdrawn long ago, isn't missed. The Change says where, for people.
13. **A fixed placeholder, and counts instead of places in history**: `found` gives how many changes, proposals and paths held a text, never their old paths or reasons, which could themselves reveal it.
14. **The core purges the current files first, through `record`**, so the current files are clean whatever the adapter offers, and `purge` is left only the history.
