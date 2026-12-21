# ADR 0010: The repository capability contract

- **Status:** Accepted by the owner on 14 December 2026. The pull request that added it (Quorfee/Quorfee#215) was merged, and the owner confirmed acceptance.
- **Feature / Task:** M0-02 / M0-02.T3 (Quorfee/Quorfee#87)
- **Implements:** [M0-02.R1](../backlog/features/M0-02.md#m0-02r1-every-core-choice-is-an-owner-accepted-decision-with-options), [M0-02.R5](../backlog/features/M0-02.md#m0-02r5-the-suite-and-app-repository-layouts-and-how-apps-inherit-are-decided) (the repository capability contract)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Gate:** owner (needs owner approval: yes)
- **Layer:** Contracts (the capability), Adapters (each repository technology)
- **Related:** [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md) ("What 'repository' means here"), [ADR 0003](0003-adapter-mechanism.md) (adapter mechanism), [ADR 0009](0009-suite-and-app-repository-layouts.md) (layouts and inheritance)

## Context

To Quorfee, a repository is anything that can ([SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md)):

1. store files and keep a full history of every change: what changed, who changed it and why;
2. be shared with the team, human and AI, with access the owner controls;
3. hold a proposed change apart until it passes its gate;
4. be copied in full by its owner at any time, history included.

The repository is a capability chosen through an adapter. The core binds to the capability, never to a version control system or hosting service. Hosting-service features such as issue tracking, review, protected branches and permissions are separate, optional capabilities, and a suite works with none of them. Where an adapter can't meet a gate or need, it raises an informer instead of weakening it (M2-07.R1). With no preference, a free option on the owner's own machine is proposed (M2-07.R2).

## Options

| Option | For | Against |
|---|---|---|
| **A. A capability contract of operations, met by repository adapters** *(recommended)* | Any technology that can do the four things can be used. Quorfee builds no version control of its own. Swapping is a suite-level Change that moves the history. | Each adapter must map the operations onto its technology, and some technologies will meet some operations only partly. |
| **B. Assume one version control system** | Simplest to build. | Builds a technology into the core and every suite, against principles 1 and 7. Rules out owners who use something else, or nothing yet. |
| **C. Quorfee's own store** | Fits exactly. | Reinvents version control. The owner would be tied to Quorfee to read their own history. |

## Recommendation: Option A

### The `repository` capability

The contract lives under `contracts/capabilities/repository/` and is used through the adapter protocol ([ADR 0003](0003-adapter-mechanism.md)).

| Operation | Does | Meets |
|---|---|---|
| `read` | Returns files as they are now, or as they were at a given point in history | 1 |
| `history` | Lists the changes to a path or to everything: an id for each, who made it, when, why, and what it changed | 1 |
| `record` | Records a change: the files changed, who made it and why. Never rewrites what is already recorded | 1 |
| `propose` | Holds a set of file changes apart from the accepted state, under an id, with who proposed it and why | 3 |
| `proposals` | Lists proposals and their state; returns a proposal's changes | 3 |
| `accept`, `withdraw` | Accepts a proposal into the accepted state, recording who accepted it and the gate that passed; or withdraws it, keeping the record | 3 |
| `access` | Reports who can read, propose and accept, at what granularity, and changes it when the owner asks | 2 |
| `export` | Writes the whole repository, history included, in the neutral history format below | 4 |
| `import` | Builds a repository from the neutral history format, history included | 4 (and swapping) |

> Superseded in part by [ADR 0013](0013-purging-recorded-history.md), when the owner approves it: an adapter that offers the optional `purge` operation removes information revealed by accident from recorded history, through a gated Change. `record`'s "Never rewrites what is already recorded" stands for every other operation, and for every adapter that doesn't offer `purge`.

- **Accepting is the gate's, not the adapter's.** The core calls `accept` only once the gate the workflow names has passed for the responsibility it needs. The adapter records it; it doesn't decide it.
- **Who made a change** is a Quorfee actor (a person, or an AI role with its provider and model), mapped by the adapter onto whatever identity its technology records. For separation of duties, two AI roles on the same provider and model count as one actor ([ADR 0007](0007-ai-provider-abstraction.md)).

### Limits and informers

Every repository adapter declares its limits in its manifest, for example: whether access can be granted per folder or only for the whole repository; whether recorded history can be altered by someone with enough access; the largest file it handles well; whether it works offline. Where a limit means a gate or need can't be met as the profile asks (for example, a gate on one folder when access is all-or-nothing), the adapter raises an informer with the options. It never quietly weakens the gate.

### The neutral history format

*Alternatives:* each adapter's own export only. Rejected: M2-07.V1 moves a suite between two adapters with its history, which needs one format both understand. An adapter's own export is still offered as an extra.

So that the owner can always take everything and leave, and so that a suite can move between repository adapters with its history (M2-07.V1), `export` and `import` use one language-neutral format, with a schema under the capability's contract: a folder holding, for each change in order, its id, its parent changes, who made it, when and why, and the files it changed with their full content or their removal; plus the proposals and their state. Any adapter can also offer its technology's own export as an extra.

### Optional, separate capabilities

Issue tracking, review discussions, enforcement of protected states by a hosting service, and hosting-service permissions are separate capabilities, each with its own adapters. A suite works with none of them: proposals and their acceptance are already in the `repository` capability, and planned work can live in `backlog/` as files ([ADR 0009](0009-suite-and-app-repository-layouts.md)).

### Examples (not defaults)

- A reference adapter that wraps a distributed version control system (for example git), running on the owner's own machine: free and offline; for example, the free, local option proposed to owners with no preference (M2-07.R2), as a proof, never a default. Proposals map to branches, acceptance to a merge recorded with the gate.
- A hosting service's adapter (for example GitHub's or GitLab's) adding the optional capabilities, offered as an informed choice.
- A test-only adapter: a plain folder with an append-only change log (M2-07.V1).

## Consequences

- **M2-07** writes the capability contract and the neutral history format, the reference adapter and the test-only one, and proves a suite moves between them keeping its history.
- **M3-10** proposes, gates and accepts Changes through `propose` and `accept`.
- **ADR 0009**'s inheritance reads earlier suite versions through `read` and moves apps out through `export`.
- **The core never names a version control system.** M0-03's check looks for one outside adapters, examples and documentation.
