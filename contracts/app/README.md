# The app description and inherited copy contracts (`app/1`, `inherited/1`)

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M2-07 / M2-07.T1 (Quorfee/Quorfee#107); `regenerate` added by M2-02.T2 (Quorfee/Quorfee#111), through [Change 0032](../../changes/0032-profile-changes-through-a-change.md)
- **Implements:** [M2-07.R3](../../backlog/features/M2-07.md#m2-07r3-an-app-repository-inherits-a-pinned-copy-and-stands-alone), and the suite version that [M2-07.R4](../../backlog/features/M2-07.md#m2-07r4-suite-changes-reach-apps-through-each-apps-own-gate) offers updates against. M2-07.T2 builds them in the core.
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Format decided by:** [ADR 0004](../../decisions/0004-document-formats.md) (Markdown with front matter for `app.md`; JSON, hashed over canonical JSON, for the inherited copy's stamp), placed by [ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)
- **Schemas:** [`app.schema.json`](app.schema.json) for `app.md`'s front matter, and [`inherited.schema.json`](inherited.schema.json) for `.quorfee/inherited/inherited.json` (JSON Schema, draft 2020-12). **Worked examples:** [`examples/`](examples/)

An app lives inside its suite repository, under `apps/<app-id>/`, or in a standalone app repository with the same layout at its root ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)). Either way it inherits the suite level, one way, and may add to it but never override it. These two contracts say which app it is and which suite version it is on, and, for a standalone app, what it inherited.

| File | Where | Inside a suite | Standalone |
|---|---|---|---|
| `app.md` | The app's root | Yes | Yes |
| `.quorfee/inherited/` | The app's root | No: the core reads the suite's files at the app's suite version, from the repository's history | Yes: the pinned copy, with its stamp `inherited.json` |

The suite lists its standalone apps in `suite.md`'s `apps` ([suite contract](../suite/README.md)), so a new suite version can be offered to each of them.

## The app description: `app.md`

Markdown with a front matter block, checked by [`app.schema.json`](app.schema.json).

| Field | What it holds |
|---|---|
| `format` | Always `app/1` for this version of the contract |
| `id` | The app's id: lower-case kebab case, at most 64 characters ([ADR 0004](../../decisions/0004-document-formats.md), decision 4) |
| `name` | The app's name as people see it: one line, at most 200 characters |
| `owner` | Who owns the app, as the profile names them |
| `suite` | The id of the suite it inherits from |
| `suite-version` | The suite version it is on |
| `regenerate` | Optional. The id of the Change that last changed the adapters the app is built with, since it was last generated: the app is marked for regeneration (rule 6) |

The body is for people: what the app is for. Nothing in it is read by a machine.

### Rules the schema can't express

M2-07.T2 enforces these in `quorfee check`, naming the file and what to do:

1. **The id never changes**, and inside a suite the app's folder is named after it: `apps/<id>/app.md`. No two apps of a suite share an id, whether inside it or listed in its `apps`.
2. **`suite` is the suite's id**: inside a suite, `suite.md`'s `id`; standalone, the stamp's `suite`.
3. **`suite-version` is a version the suite has had.** Inside a suite, it is no later than `suite.md`'s `version`, and the core finds the files at that version through the repository's history ([repository capability](../capabilities/repository/README.md)). Standalone, it equals the stamp's `suite-version`.
4. **`suite-version` only moves forward, and only through a Change in the app**, through the app's own gate. Until M3-10 lands, that gate is the owner's approval, recorded in the app's Change record (M2-07.R4). An app may stay on an earlier version for as long as its owner chooses.
5. **Unknown fields are ignored** by a reader, so a later minor version can add optional fields. A new major version changes `format`.
6. **`regenerate` is written by the core, never by hand** (M2-02.R2). Applying a Change to the profile that changes its adapters (`quorfee profile --apply`) sets it, to that Change's id, in every app inside the suite; a standalone app gets it, with the id of the Change it takes the version by, when it takes a suite version whose profile binds other adapters than its copy did. A later such Change replaces the id. Whatever regenerates the app, which comes with app generation (Iterations 5 and 6), removes it. Nothing about it changes the app's requirements.

## The inherited copy: `.quorfee/inherited/`

A standalone app keeps a pinned copy of what it inherits, as it was at one suite version, so it makes complete sense cut off from its suite (M2-07.R3). The copy holds, at the same paths as in the suite:

- `profile.md` and `pins.json`;
- the rules, roles, responsibilities, skills, workflows and theme folders;
- the bundle the suite has installed, under `.quorfee/`.

Nothing else is inherited: not the suite's changes, decisions, backlog, other apps or guidance documents ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)). Beside the copy is its stamp, `inherited.json`, checked by [`inherited.schema.json`](inherited.schema.json):

| Field | What it holds |
|---|---|
| `format` | Always `inherited/1` |
| `suite`, `suite-version` | The suite's id, and the suite version the copy is of |
| `source` | *Optional.* Where new suite versions can be fetched from, as text the suite's repository adapter understands. Only fetching an update reads it |
| `files` | Every file in the copy except the stamp, each with its `path` and `sha256` |
| `integrity` | `sha256`: the hash of the stamp itself, as below |

### Rules the schema can't express

M2-07.T2 enforces these in `quorfee check`:

1. **Paths are the suite's own**, use `/`, and start with one of the kinds listed above. No two paths may differ only in letter case.
2. **`files` is sorted** by path, comparing the paths' UTF-8 bytes, and lists every file under `.quorfee/inherited/` except `inherited.json`. A file in the copy but not in `files`, or in `files` but not in the copy, fails the check.
3. **File hashes** are SHA-256 over each file's exact bytes, as 64 lower-case hexadecimal characters.
4. **The integrity hash** is SHA-256 over the stamp with its `integrity` field removed, in canonical JSON ([RFC 8785](https://www.rfc-editor.org/rfc/rfc8785)). It covers the suite's id, version and source as well as the file list.
5. **The copy is never edited by hand.** Only taking a new suite version, through a Change in the app, replaces it, and replaces the whole copy and its stamp together. A copy that doesn't match its stamp fails the check and raises an informer (`quorfee check`, [command line contract](../cli/README.md)).
6. **Nothing needs the suite to be reachable.** The app is checked against the copy alone. `source` is read only when someone asks to fetch a newer suite version.
7. **Unknown fields are ignored** by a reader, which the integrity hash still covers. A new major version changes `format`.

## Inheritance is one way

An app's effective setup is what it inherits plus what it adds (M2-07.R3). These hold inside a suite and standalone alike, and M2-07.T2 enforces them in `quorfee check`:

1. **An app may add** rules, roles, responsibilities and skills of its own, in its own folders of the same names ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md), the app layout).
2. **An app file with the same id as an inherited one fails the check** and raises an informer, whatever it says, including a file that would retire an inherited default. The override is either dropped or proposed as a suite-level Change. An id is a file's front matter `id` where its contract gives one, and otherwise its file name without `.md`.
3. **An inherited capability binding or pin is never changed in the app.** An app's own `profile.md` and `pins.json` exist only if it adds an adapter for a capability the suite doesn't bind; binding one the suite already binds fails the check and raises an informer (M2-08.R3).
4. **A suite change reaches the app only as a Change in the app**, through its own gate (M2-07.R4): standalone, it replaces the copy; inside the suite, it moves `suite-version` on. `quorfee status` shows each app's suite version, and what taking a newer one would change, in plain English.

## Worked examples

- [`examples/app.md`](examples/app.md): an app on suite version `0.2.0` of the example suite of the [suite contract](../suite/README.md).
- [`examples/inherited.json`](examples/inherited.json): a stamp for a copy of five files at suite version `0.2.0`, fetched from a folder beside the app. The files are illustrative and aren't in the repository: each `.json` file's hash is of the text `{}`, and each other file's of `# ` followed by its path, each followed by one `LF`. Its integrity hash is computed exactly as rule 4 says, and Quorfee's CI recomputes it.

The ids, names and people in them are illustrative.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **One contract folder for the app and its copy**, as the decision folder holds both the record and the log. Each file kind has its own format id, so each is versioned on its own ([ADR 0004](../../decisions/0004-document-formats.md), decision 5).
2. **`suite` and `suite-version` are separate fields**, not one nested field, so `app.md`'s front matter stays the plain `key: value` lines every other front matter contract uses.
3. **Whether an app is standalone isn't written down.** It is standalone when it has `.quorfee/inherited/`; writing it in `app.md` as well would give one fact two homes.
4. **The integrity hash covers the whole stamp**, not only the file list ADR 0009 names, as the bundle's does ([bundle contract](../bundle/README.md), rule 4), so the suite version can't be changed without the hash changing.
5. **The inherited bundle keeps its suite path, `.quorfee/`, inside the copy.** Every inherited file has the same path in the copy as in the suite, so one rule finds them all.
6. **Each schema is self-contained.** The core builds each contract's schema in on its own, so `inherited.schema.json` repeats the id and version shapes rather than referring to `app.schema.json`.
7. **Same id means contradicts.** The check can't judge whether two rules disagree in meaning, but it can see that an app file takes an inherited file's place. Treating that as the override M2-07.R3 forbids keeps inheritance one way with nothing to interpret. An app that adds a rule under a new id is accepted.
8. **The suite lists its standalone apps** in `suite.md` ([suite contract](../suite/README.md), decision 4), and a standalone app names where to fetch from in its stamp's `source`. Both are read only through the suite's repository adapter.
9. **A suite version's files are those of the change that first gave `suite.md` that version** (M2-07.T4). A version is published by raising it, so what was recorded after the raise belongs to the next version. The core finds that change through `history` and `read`, by what `suite.md` says (repository capability, rule 2).
10. **A stamp's `source` is the suite's folder, from the app's, written with `/`**, such as `../example-suite`, until repositories are shared across machines (M4-09), as a suite's `location` is ([suite contract](../suite/README.md), decision 5).
11. **An app moved out of its suite keeps the changes that touched its folder, in order, as one line of history** (M2-07.T4). Who made each, when and why are kept exactly. Where the suite's history branched and joined, the app's is one line, since a change that didn't touch the app has no place in it. A proposal is kept only when it touched the app, from the latest kept change at or before its base, and an acceptance only with its proposal.
12. **The app's gate for taking a suite version is the responsibility `approve-app-change`** (M2-07.T4). `quorfee update --offer` proposes the Change, titled `Take suite version <version> of <suite id>`, and `quorfee update --apply` takes the version only once that Change is approved, recording the files, the Change record and the decision log in one change ([command line contract](../cli/README.md)). Until M2-02 checks who holds each responsibility, approving it is the owner's step, as rule 4 says.
13. **The informer `check` raises for each contradiction recommends the choice that keeps the app working and the suite unchanged** (M2-07.T6): for an app file with an inherited id, giving it an id of its own; for a changed binding, dropping the app's; for a copy that doesn't match its stamp, putting it back as last recorded. Proposing the change to the suite is always one of the options.
14. **`regenerate` holds one Change id, not a list** (M2-02.T2), because one regeneration answers every adapter change before it, and the decision log already lists them all. A plain string keeps `app.md` a document every reader of front matter reads.
