# Change 0001: The suite repository

- **Status:** Approved by the owner on 13 December 2026. Backlog edits applied.
- **Kind:** Suite-level change to Quorfee's own suite (ideas and backlog). No Vision document changes.
- **Requested by:** owner, in conversation, 13 December 2026
- **Drafted by:** an AI agent session, acting for the architect role
- **Gate:** owner (Quorfee's own profile: ideas and backlog changes need owner approval)
- **Route:** adapter. The owner chose this on 13 December 2026, rather than adding a new exception to [SELF_APPLIED.md](../SELF_APPLIED.md).

> This record's format is provisional. The Change format is settled by M2-06. Until then, this file holds the change record. The owner approved the change on 13 December 2026, and the edits in sections 2 to 8 have been applied to `IDEAS.md` and `ISSUES.md` exactly as written below.

## What

Make a repository the place where a suite and its apps live:

1. Setting Quorfee up provisions a **suite repository** holding the suite level: profile, rules, roles, responsibilities, skills, governance, adapter choices and decision log.
2. Each app lives either in the suite repository or in its own **app repository**, which inherits the suite's files as a pinned, versioned copy.
3. Each app's requirements, memory, issues, change records, tests and code live with the app.
4. Documents are Markdown, and any part a machine must check has a declared structure and a schema.
5. The repository is a **capability chosen through an adapter**, like storage or hosting. The reference adapter wraps a distributed version control system (for example git). Hosting-service features such as issue tracking, review and permissions are separate adapters.

The full idea is in [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md) (draft, included in this change).

## Why

- The work already depends on a repository. Holding governance, knowledge and configuration there too gives version control, change control and audit with nothing extra to build or keep in step.
- People and AI roles read the same files. That is how Quorfee itself is already being built.
- It makes several things the backlog already assumes concrete: the profile "stored in the repo" (M2-02), the bundle installed "into a target repository" (M1-01), app memory "in the app repository" (M2-06.R3). Today none of them says which repository, or how a suite's repository relates to an app's.

## Vision check

| Principle or rule | How the change meets it |
|---|---|
| Minimalistic | No technology is built in. The repository is a capability met by an adapter that wraps existing tools. Quorfee builds no version control of its own. |
| Adaptive | The adapter can be swapped. Its limits are raised as informers. Changing the adapter is a suite-level Change that keeps the history. |
| Open | The owner owns the repository and its history, and can copy it out at any time. App repositories stand alone. |
| Governed | Every change is recorded with full history. Gates still bind to responsibilities in the profile. Hosting-service enforcement such as protected branches is an optional adapter, never assumed. |
| Goal focused | The idea states goals ("full history", "can be copied in full"). Products appear only as examples of what an adapter might wrap. |
| Role based | No change to roles. Roles record and read their work in the repository. |
| Layered | Inheritance runs one way, suite to app, through a pinned, versioned copy, which is a declared contract. A generated app never depends on Quorfee or the suite being present. Secrets and live data stay out. |
| Quorfee applied to itself | Naming a product inside the reference adapter is already covered by exception E4 (adapters name products). **No new exception is needed.** Quorfee's own suite choosing git and GitHub is a choice in its owner's profile, which is what the Governed principle allows. |

Conclusion: no conflict with the Vision. The format ADR (M0-02.T3) currently says "YAML/JSON plus schema". [LAYERS.md](../LAYERS.md) gives YAML and JSON only "for example", so Markdown with a schema for its structured parts is within the Vision. The change is to the ADR's starting point, not to the Vision.

## Proposed edits

### 1. Add the idea document

Add [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md), marked "Draft, pending owner approval", as included in this change.

### 2. `IDEAS.md`

Under "### Architecture", after the Consistency and Memory entry, add:

```markdown
- [The Suite Repository](SUITE_REPOSITORY.md)
```

### 3. `ISSUES.md`: conventions for agents

Add this bullet after the "Consistency and memory" bullet:

```markdown
- **Suite repository** ([SUITE_REPOSITORY.md](SUITE_REPOSITORY.md)). A suite and its apps live in repositories: the suite level in a suite repository, and each app either in it or in an app repository that inherits a pinned, versioned copy of the suite's files. The repository is a capability chosen through an adapter. Never assume a particular version control system or hosting service in the core, a contract or a requirement. Secrets and the owner's live data never go in a repository.
```

### 4. `ISSUES.md`: M0-02 (decision records)

Add a new Requirement after M0-02.R4:

```markdown
### M0-02.R5: The suite and app repository layouts, and how apps inherit, are decided
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** SUITE_REPOSITORY.md

**Acceptance criteria**
- [ ] The layout ADR proposes the layout of a suite repository and of an app repository (inside the suite or standalone), separate from Quorfee's own monorepo layout.
- [ ] It defines how an app repository inherits from its suite: a pinned copy carrying the suite version and an integrity hash, one-way, with additions allowed and overrides raised as informers.
- [ ] It defines the repository capability contract (history with attribution, shared access controlled by the owner, proposed changes held apart until gated, full export with history), independent of any version control system.
```

In M0-02.T3, change "**Implements:** M0-02.R1, M0-02.R4" to "**Implements:** M0-02.R1, M0-02.R4, M0-02.R5", and replace its description with:

```markdown
Format of profiles, roles, responsibilities, skills, workflows, change records and issues: Markdown for documents people read and write, with a declared structure (for example front matter or field lines) and a schema for every part a machine checks; YAML/JSON plus schema where only machines read. Rules expression (policy-as-code); AI provider abstraction; Quorfee's monorepo layout (M0-02.R4); suite and app repository layouts, inheritance and the repository capability contract (M0-02.R5).
```

In M0-02.V1, add to the checklist: "The repository ADR names no version control system outside its examples, and the inheritance mechanism needs no live link to the suite."

### 5. `ISSUES.md`: M1-02 (`quorfee init`)

Replace the third acceptance criterion of M1-02.R1:

```markdown
- [ ] `init` provisions a suite repository through the profile's repository adapter (proposing a free, local option if the owner has no preference), or initialises an app repository from an existing suite; either way it installs the bundle and provides a hook for the profile interview. Until M2-01 lands the hook writes a placeholder profile. Until M2-07 lands, `init` works in an existing repository.
```

Change the title of M1-02.V1 to "Empty folder to a valid suite repository on all three OSs" and its first sentence to: "On Linux, macOS and Windows runners without the core's language installed: empty folder → `quorfee init` with non-interactive flags → a suite repository with a valid `.quorfee/`; then `status` and `upgrade` succeed and `--help` lists every flag."

### 6. `ISSUES.md`: M2-02 (profile)

- Change the Feature description's "stored in the repo" to "stored in the suite repository".
- In M2-02.R1, change "(the adapters for app framework, hosting, storage, identity and target platforms)" to "(the adapters for repository, app framework, hosting, storage, identity and target platforms)".

### 7. `ISSUES.md`: M2-06 (change record and decision log)

Change "an append-only, tamper-evident decision log in the repo" to "an append-only, tamper-evident decision log, kept as plain text in the suite or app repository it governs".

### 8. `ISSUES.md`: new Feature M2-07

Add after M2-06, before the `---` that ends Iteration 2:

```markdown
## M2-07: Suite repository and app inheritance
- **Type:** Feature
- **Milestone:** Iteration 2 – Profiles, adapters, rules and change records
- **Labels:** platform, suite
- **Owning role:** architect
- **Layer:** Suite level
- **Depends on:** M1-02, M2-02, M2-06
- **Context:** SUITE_REPOSITORY.md, LAYERS.md, CONSISTENCY.md, ADAPTERS.md

A suite lives in a suite repository, and each app lives in it or in an app repository that inherits the suite's files. The repository is a capability met by an adapter.

### M2-07.R1: The repository is a capability chosen through an adapter
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Minimalistic
- **Source:** SUITE_REPOSITORY.md, ADAPTERS.md

**Acceptance criteria**
- [ ] The repository capability contract (M0-02.R5) is written as a language-neutral schema under `contracts/capabilities/`.
- [ ] The core binds to the capability, never to a version control system or hosting service.
- [ ] Hosting-service features (issue tracking, review, protected branches, permissions) are separate, optional capabilities. A suite works with none of them.
- [ ] Where a repository adapter can't meet a gate or need, it raises an informer instead of weakening it.

### M2-07.R2: A suite repository can be provisioned with nothing to buy
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** SUITE_REPOSITORY.md, INFORMED_CHOICE.md

**Acceptance criteria**
- [ ] `quorfee init` provisions a suite repository holding the profile, rules, roles, skills and decision log.
- [ ] With no owner preference, the proposed repository adapter is free and runs on the owner's own machine. Hosted or paid options are offered as informed choices.
- [ ] The owner can export the whole repository, history included, at any time.

### M2-07.R3: An app repository inherits a pinned copy and stands alone
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** SUITE_REPOSITORY.md, LAYERS.md

**Acceptance criteria**
- [ ] An app can be created inside the suite repository or as a standalone app repository, and can be moved out later with its history.
- [ ] A standalone app repository holds a pinned copy of what it inherits, with the suite version and an integrity hash, and validates with the suite unreachable.
- [ ] Inheritance is one-way. An app may add rules, roles or skills. An app file that contradicts an inherited one fails `quorfee check` and raises an informer.

### M2-07.R4: Suite changes reach apps through each app's own gate
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** SUITE_REPOSITORY.md, LIFECYCLE.md

**Acceptance criteria**
- [ ] A new suite version is offered to each app repository as a Change, through the app's gate.
- [ ] `quorfee status` shows the suite version each app is on, and what an update would change, in plain English.

### M2-07.R5: Secrets and live data never enter a repository
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed
- **Source:** SUITE_REPOSITORY.md, SECURITY_MANAGEMENT.md, DATA_STORAGE.md

**Acceptance criteria**
- [ ] `quorfee check` fails when a suite or app repository contains a secret or the owner's live data.
- [ ] Secrets are referenced only through the owner's secret store.

### M2-07.T1: Write the repository capability and inheritance schemas
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M2-07.R1, M2-07.R3

### M2-07.T2: Implement provisioning, inheritance, update offers and checks in the core
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-07.R2, M2-07.R3, M2-07.R4, M2-07.R5

### M2-07.T3: Write the reference repository adapter, wrapping a distributed version control system
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M2-07.R1, M2-07.R2

Wraps existing tooling (proposed: git). It is a proof, not a default. It runs out of process, like every adapter.

### M2-07.V1: Swap the repository adapter with no other change
- **Type:** Test
- **Verifies:** M2-07.R1
- **Test level:** Contract

The capability contract tests pass on the reference adapter and on a test-only second adapter (for example a plain folder with an append-only change log). Moving a suite from one to the other keeps its history and changes no profile entry other than the adapter.

### M2-07.V2: Empty folder to suite repository, then export
- **Type:** Test
- **Verifies:** M2-07.R2
- **Test level:** Integration

With no preference given, `quorfee init` proposes a free, local adapter and provisions a suite repository. Export it and confirm that the full history is present.

### M2-07.V3: A standalone app inherits, stands alone and takes updates through its gate
- **Type:** Test
- **Verifies:** M2-07.R3, M2-07.R4
- **Test level:** Integration
- **Sample domains:** Both

Create one sample app inside the suite and one standalone. Make the suite unreachable and confirm that the standalone app validates. Add an app-level rule (accepted) and a contradicting override (fails check, informer raised). Publish a new suite version and confirm that it waits for each app's gate, and that `status` shows both apps' versions.

### M2-07.V4: Secrets and live data are refused
- **Type:** Test
- **Verifies:** M2-07.R5
- **Test level:** Integration

Add a credential and a sample data export to a suite repository and to an app repository. `quorfee check` fails on each and names the file.
```

## Not changed, but worth noting

- **M8-02, "Standalone app from a suite app"**, is about an app *running* standalone with an offline copy of suite data. A standalone *app repository* is a different thing. If the overlap in names causes confusion, a later change could rename one of them. This change leaves M8-02 as it is.
- **M1-01** already installs the bundle into a repository under `.quorfee/`. It needs no edit. The bundle becomes part of what a suite repository holds.

## Informer: where issues live

**Limit hit:** the backlog's "Issue structure" section plans to load issues into GitHub, with custom issue types and organisation issue fields. That makes one hosting service's features the place where Quorfee's own work is tracked, and that sits awkwardly with the suite repository idea, where the Markdown in the repository is the record.

**Options:**

1. **Keep as is.** The Markdown is drafted in the repository and loaded into GitHub, which then becomes the record. *Consequences:* no change now; the record of Quorfee's own work depends on one vendor's features; and users would see Quorfee practising something different from what it recommends.
2. **The Markdown in the repository stays the record, and GitHub mirrors it** through an issue-tracker adapter in Quorfee's own profile. *Consequences:* closer to the idea and portable; GitHub keeps its boards and notifications; needs a two-way sync, or a rule that edits are made in the Markdown only.
3. **Markdown only, with no tracker.** *Consequences:* simplest and fully portable; loses boards, notifications and links between issues and pull requests.

**Recommendation:** option 2, decided when the M7-02 issue pipeline is designed. No edit to the "Issue structure" section is proposed in this change. It is raised here so the choice is made deliberately.

**Decided by:** owner. Open: deferred to M7-02, as recommended, when the owner approved this change.

## Approval

- [x] Owner approves the idea document as a draft idea (13 December 2026).
- [x] Owner approves the backlog edits in sections 2 to 8 (13 December 2026). Applied.
- [x] Informer on where issues live: deferred to M7-02, as recommended.
