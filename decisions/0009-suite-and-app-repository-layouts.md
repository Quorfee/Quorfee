# ADR 0009: Suite and app repository layouts, and how apps inherit

- **Status:** Accepted by the owner on 14 December 2026. The pull request that added it (Quorfee/Quorfee#215) was merged, and the owner confirmed acceptance.
- **Feature / Task:** M0-02 / M0-02.T3 (Quorfee/Quorfee#87)
- **Implements:** [M0-02.R1](../backlog/features/M0-02.md#m0-02r1-every-core-choice-is-an-owner-accepted-decision-with-options), [M0-02.R5](../backlog/features/M0-02.md#m0-02r5-the-suite-and-app-repository-layouts-and-how-apps-inherit-are-decided) (layouts and inheritance)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Gate:** owner (needs owner approval: yes)
- **Layer:** Suite level, App level (the layouts are contracts)
- **Related:** [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md), [Change 0001](../changes/0001-suite-repository.md), [Change 0002](../changes/0002-starting-points.md), [ADR 0004](0004-document-formats.md) (formats), [ADR 0008](0008-quorfee-repository-layout.md) (Quorfee's own source layout, which is separate), [ADR 0010](0010-repository-capability.md) (what a repository must do)

## Context

- A suite repository holds the suite level: profile, rules, roles, responsibilities, skills, governance, adapter choices, theme and decision log. Each app lives inside it or in its own app repository, which inherits the suite's files ([SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md)).
- Everything an app's development produces lives with the app: its requirements, memory, issues, change records, tests and code.
- Inheritance is one way, suite to app. A standalone app keeps a **pinned copy**, stamped with the suite version and an integrity check, and **never relies on a live link** (M2-07.R3). A suite change reaches each app as a Change through the app's own gate, and an app may stay on an earlier suite version for a while (M2-07.R4).
- The bundle installs under `.quorfee/` (M1-01.R2). Secrets and live data never enter a repository (M2-07.R5).
- Quorfee's own repository is its own first suite: its governance files must sit where this layout puts them, without moving its source (M0-03.R4).

## Options

| Option | For | Against |
|---|---|---|
| **A. Named top-level folders, one per kind of thing, with apps under `apps/`; a standalone app repository has the same app layout at its root** *(recommended)* | Anyone browsing finds things by name, with no tool. An app looks the same inside the suite or standalone, so moving it out is a move, not a conversion. | Top-level folders mix with whatever else an owner keeps there. |
| **B. Everything Quorfee reads under one hidden folder** (for example `.quorfee/`) | Leaves the root to the owner. | Hides the suite's governance from the people it belongs to. Hidden folders are skipped by many tools and people. |
| **C. A single manifest file listing where each kind lives** | Fits any existing repository. | Every reader must read the manifest first; layouts differ between suites, which makes help and examples harder. Can be added later if needed. |

**Recommendation: A.** Only the installed bundle and the inherited copy, which nobody edits by hand, go under `.quorfee/`.

## The suite repository

| Path | Holds | Format |
|---|---|---|
| `suite.md` | The suite's id, name and current **suite version**, and what it is for | Markdown with front matter |
| `profile.md` | The owner's profile: governance, who fills each role, who holds each gate's responsibility, and the capability bindings to adapters (the technology profile) | Markdown with front matter |
| `pins.json` | The machine-read part of the profile: each pinned adapter's version and integrity hash, and the runtime, libraries and build tools it brings, with their versions and licences. Together, `profile.md` and `pins.json` are what M2-08.R3 calls "the profile" | JSON |
| `rules/` | The suite's rules, one per file ([ADR 0006](0006-rules-expression.md)) | Markdown |
| `roles/`, `responsibilities/` | The suite's roles and responsibilities: its own, and any that replace a bundle default ([ADR 0005](0005-roles-and-responsibilities-format.md)) | Markdown |
| `skills/`, `workflows/` | The suite's own skills and workflow patterns | Markdown |
| `theme/` | The theme (M2-05) | Markdown, with any brand assets the repository can hold |
| `changes/` | Change records for the suite | Markdown |
| `decisions/` | The decision log: governance and architecture decisions, with a tamper-evident index (M2-06) | Markdown, and JSON for the index |
| `backlog/` | The suite's planned work, when it is kept as files rather than in an issue-tracking service | Markdown |
| `apps/<app-id>/` | Each app kept inside the suite, in the app layout below | |
| `.quorfee/` | The installed bundle: default roles, responsibilities, skills, workflows, templates and schemas, with its version and integrity hash. Changed only by `quorfee init` and `quorfee upgrade` | As shipped |
| Other Markdown at the root, and `docs/` | The suite's own guidance for people: its vision, ideas, readme | Markdown |
| Files a tool needs at its own fixed path | For example an AI tool's instruction files or a hosting service's settings, placed by their adapters | As that tool needs |

**Bundle defaults and the suite.** Defaults in `.quorfee/` are used unless the suite's own folder has a file with the same id, which replaces the default for this suite. That is the owner's right over their own suite, made through a Change. `quorfee upgrade` reports any replaced default that changed in the new bundle, so the owner can choose again.

> Amended by the owner on 15 December 2026 ([Change 0007](../changes/0007-retired-roles-and-responsibilities.md)). A suite retires a default role or responsibility with a file of the same id in its own folder, marked `retired: true`.

## The app layout

The same inside a suite (`apps/<app-id>/`) and at the root of a standalone app repository.

| Path | Holds |
|---|---|
| `app.md` | The app's id, name, owner, and the **suite version it is on** |
| `requirements/` | The requirements, in the requirements language ([ADR 0002](0002-requirements-language.md)) |
| `memory/decisions/` | Technology-free build decisions and the structure of each screen ([CONSISTENCY.md](../CONSISTENCY.md), M2-06.R3) |
| `memory/technology/<adapter-name>/` | Each adapter's technology state, in the adapter's own format ([ADR 0003](0003-adapter-mechanism.md)) |
| `tests/` | Tests derived from the requirements, using only the adapters' declared test interfaces |
| `code/` | The generated app: the owner's code, laid out inside by the adapters that produce it |
| `rules/`, `roles/`, `responsibilities/`, `skills/` | What this app **adds** to the suite's. Never a replacement |
| `profile.md`, `pins.json` | Only if the app adds an adapter: its capability binding and pins (M2-08.R3). An inherited binding or pin is never changed here; that fails `quorfee check` and raises an informer |
| `changes/`, `backlog/` | The app's own change records and planned work |
| `.quorfee/inherited/` | **Standalone only:** the pinned copy of what the app inherits |

## Inheritance

- **What is inherited:** `profile.md`, `pins.json`, `rules/`, `roles/`, `responsibilities/`, `skills/`, `workflows/`, `theme/`, and the bundle the suite has installed. Not the suite's changes, decisions, backlog, other apps, or guidance documents.
- **The pinned copy** (standalone apps) is those files as they were at one suite version, under `.quorfee/inherited/`, with `inherited.json`: the suite's id and version, every file's path and SHA-256 hash, and one hash over that list in canonical JSON ([ADR 0004](0004-document-formats.md)). `quorfee check` validates the app against the copy alone. Nothing needs the suite to be reachable.
- **An app inside the suite** has no copy. Its `app.md` names the suite version it is on, and the core reads the suite's files as they were at that version, from the repository's history ([ADR 0010](0010-repository-capability.md)). A suite version is the recorded change that set that version in `suite.md`; the core finds it with `history` and reads at it with `read`. So it follows the same rules, just without the copy.
- **One way.** The app's effective setup is what it inherits plus what it adds. An app file with the same id as an inherited one fails `quorfee check` and raises an informer: the override is either dropped or proposed as a suite-level Change (M2-07.R3).
- **Taking a new suite version** is a Change in the app, through the app's own gate: it replaces the copy (or moves `app.md`'s suite version on), and shows in plain words what changes. Until it passes, the app stays where it is, and `quorfee status` shows each app's suite version (M2-07.R4).
- **Getting a new copy** needs the new suite version from somewhere: the suite repository through its adapter, or an exported release of the suite. Only fetching an update needs that; using and checking the app never does.
- **Moving an app out** of the suite creates the pinned copy at the app's current suite version and takes the app's history with it ([ADR 0010](0010-repository-capability.md), export).

## What never goes in

Secrets (only references to the owner's secret store), the owner's live data, and large binary assets the repository adapter can't handle, which raise an informer instead (M2-07.R5, [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md)).

## Quorfee's own repository

Quorfee's repository is a suite whose work is the framework itself. Its governance files already sit where this layout puts them, so nothing moves (M0-03.V3):

| Quorfee's file | Where this layout puts it |
|---|---|
| `ETHOS.md`, the other Vision and idea documents, `README.md`, `ISSUES.md` | The suite's own guidance, at the root |
| `docs/` | The suite's own guidance |
| `backlog/` | The suite's planned work |
| `changes/` | Change records |
| `decisions/` | The decision log, starting with these decision records |
| `CLAUDE.md` | An AI tool's instruction file at its fixed path |

`suite.md`, `profile.md` and `pins.json` are added when their Features land (M2-02, M2-08); Quorfee's own profile records its owner's choices like anyone else's. The framework's source areas ([ADR 0008](0008-quorfee-repository-layout.md)) sit beside them. Where a source area has the same name as a suite folder (`roles/`, `skills/`, `workflows/`), it holds the bundle's defaults; Quorfee's own suite uses those defaults as they are, so there is no conflict. If it ever needs roles of its own that differ from the defaults, an informer is raised.

## Consequences

- **M2-07** writes the layout as a contract and builds inheritance, the check, the pinned copy and moving an app out.
- **M1-01** installs the bundle under `.quorfee/`; **M1-02** `init` creates `suite.md` and the empty folders; **M2-02** writes `profile.md`; **M2-08** writes `pins.json`.
- **M0-03.V3** checks Quorfee's own repository against the table above.
