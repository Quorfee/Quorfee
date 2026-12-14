# ADR 0003: The adapter mechanism

- **Status:** Accepted by the owner on 14 December 2026. The pull request that added it (Quorfee/Quorfee#215) was merged, and the owner confirmed acceptance.
- **Feature / Task:** M0-02 / M0-02.T2 (Quorfee/Quorfee#86)
- **Implements:** [M0-02.R1](../backlog/features/M0-02.md#m0-02r1-every-core-choice-is-an-owner-accepted-decision-with-options), [M0-02.R2](../backlog/features/M0-02.md#m0-02r2-a-requirement-can-be-written-with-no-technology-and-consumed-by-two-different-adapters), [M0-02.R3](../backlog/features/M0-02.md#m0-02r3-quorfees-implementation-language-stays-inside-its-core)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Gate:** owner (needs owner approval: yes)
- **Layer:** Contracts (the adapter interface), Adapters
- **Inputs:** the feasibility spike ([REPORT.md](../spikes/feasibility/REPORT.md) section 10, "The adapter mechanism"), [Change 0005](../changes/0005-feasibility-spike-decision.md)
- **Related:** [ADR 0001](0001-core-and-cli-language.md) (core language, containment rule 2), [ADR 0002](0002-requirements-language.md) (requirements model), [ADAPTERS.md](../ADAPTERS.md), [LAYERS.md](../LAYERS.md)

> This record decides how adapters are packaged, how the core talks to them, how they change an app, and how they are versioned and swapped. The operations of each capability (storage, UI, hosting, identity, repository, AI provider) are designed in the Features that build them, starting with storage in M4-03. Contracts live under `contracts/` ([ADR 0008](0008-quorfee-repository-layout.md)), and an app's technology state under `memory/technology/` ([ADR 0009](0009-suite-and-app-repository-layouts.md)).

## Context

- An adapter makes technology-free requirements work on one technology choice. It wraps existing technology, knows its limits, and raises an informer when a need goes beyond them ([ADAPTERS.md](../ADAPTERS.md)).
- [LAYERS.md](../LAYERS.md): an adapter is data, templates and skills, plus, where it needs to run code, a program the core talks to through a language-neutral protocol, never an in-process plugin. Nobody has to know the core's language to write one ([ADR 0001](0001-core-and-cli-language.md), rule 2).
- The core binds to capabilities, never to a particular adapter (M4-03.R1).
- The spike's lessons (report section 10), adopted in Change 0005:
  1. **Change the app as it is.** Regenerating from the requirements lost data and drifted. Full rebuild is only for a new app or a new technology, with a declared conversion of the data.
  2. **App memory has two parts**: technology-free decisions, and the adapter's **technology state** (schema and migration history, data format version, interface names). The second belongs to the adapter's layer.
  3. **Record what people see as structure**, and compare it at every build.
  4. **The test interface is a declared, versioned contract.**
  5. **Building must be able to stop and ask.** A choice that changes behaviour or data stops the work.
  6. **Pin the toolchain with the adapter.**

## Decision 1: what an adapter is

*Alternatives:* an adapter as code only (a library or program with no manifest or skills). Rejected: [LAYERS.md](../LAYERS.md) defines an adapter as data, templates and skills, plus a program only where code is needed, and the core must read limits and terms without running anything.

An adapter is a versioned **package** with:

| Part | Holds | Read by |
|---|---|---|
| **Manifest** | Id, version, the capabilities it meets and their contract versions, the requirements-language versions it consumes, its declared **limits** (M4-03.R4), the **licence and terms** of the technology it wraps (M4-03.R5), its **pins** (runtime, libraries, build tools: Change 0005), its **test interface** (M4-03.R6), and how to run its program, if it has one. A document with a schema under `contracts/adapter/`. | The core |
| **Skills and templates** | How a building role, human or AI, builds and changes apps on this technology: what the spike's stack briefs were. | Building roles |
| **Program** *(optional)* | The adapter's own operations, for anything better done by code than by a role: assessing requirements against its limits, making schema changes and migrations, recording its technology state, taking a structural inventory of screens, converting data. Written in any language. | The core, through the protocol below |

An adapter with no program is valid: its skills and templates do the work, and the core checks its limits from the manifest alone.

**Who builds.** The building roles build, following the adapter's skills, as the profile assigns them (M3-01). The adapter's program does what must be the same every time. Neither changes a requirement.

## Decision 2: the protocol between the core and an adapter's program

### Options

| Option | For | Against |
|---|---|---|
| **A. One process per operation: a JSON request on standard input, a JSON response on standard output** *(recommended)* | The simplest thing any language can do, including a shell script. No server, no port, no state between calls, nothing to keep running. Easy to test: a request file in, a response file out. Stopping to ask is natural: the operation ends with "needs a choice", and the core calls it again with the decision. | A new process for every operation (cheap at the scale of building an app). No streaming of progress; logs go to standard error instead. |
| **B. A long-running process speaking JSON-RPC 2.0 over standard input and output** | An open standard, used by editor language servers and chat tool servers. Can stream progress and ask questions mid-operation. | More for every adapter author to write: message framing, concurrency, lifecycle. State held between calls makes failures harder to repeat. |
| **C. A network service (HTTP or gRPC)** | Adapters could run anywhere, even remotely. | Ports, start-up, authentication and network security for every adapter, on every machine. gRPC needs its own toolchain in each language. |
| **D. In-process plugins** | Fastest. | Ruled out by [LAYERS.md](../LAYERS.md) and ADR 0001: it ties adapters to the core's language. |

### Recommendation: Option A

- The manifest names the command that runs the program, and the runtime it needs, pinned. If that runtime isn't on the machine, the core says so plainly and raises an informer; it never installs or substitutes one quietly.
- **Request:** `{ "protocol": "1.0", "operation": "...", "capability": "...", "input": { ... } }`. The input always uses published models: the requirements model ([ADR 0002](0002-requirements-language.md)), the app memory, and the adapter's own previous technology state.
- **Response:** `{ "status": "done" | "needs-choice" | "refused" | "failed", "result": { ... }, "informers": [ ... ] }`.
  - **needs-choice** stops the work. It carries one or more informers, each with its options and consequences ([INFORMERS.md](../INFORMERS.md), M3-09). The core takes them to whoever the profile names, and calls the operation again with the decision. Choices of wording or layout can be batched for one quick confirmation ([CONSISTENCY.md](../CONSISTENCY.md)).
  - **refused** means the request is outside what the adapter can do, with the reason in users' terms.
- Standard error is a log, never parsed. The exit code says only whether a response was written.
- Every message has a schema under `contracts/adapter/`. The protocol is versioned. B can be added later as a second protocol version, through a Change, if streaming proves necessary.
- **Running an adapter is running someone else's code.** The core runs it in the app repository's working folder only, passes no secret the profile hasn't granted to that adapter, and the manifest declares any network access it needs. The Security Officer (`approve-security`) approves adapters before they are pinned.

### Operations

Every program can offer these common operations; each capability's contract adds its own (designed in M4-03 and later Features).

| Operation | Does |
|---|---|
| `assess` | Compares a requirements model, or a change to one, with the adapter's limits. Returns informers for anything beyond them, before any work starts (M4-03.R4). |
| `apply` | Makes the change to the app as it is: for storage, the schema change and a migration that carries out the requirement's existing-data clause (M4-01.R5, M4-02). Returns the files changed and the new technology state. |
| `state` | Returns the adapter's technology state for the app memory. |
| `inventory` | For capabilities people see: the structure of each screen, for the structural comparison (M5-04.R2). |
| `convert` | The declared conversion of an app's data from another adapter's technology state, used only when rebuilding or swapping (M4-02). |

## Decision 3: changing apps in place

*Alternatives:* regenerate the whole app from the requirements at every change. Rejected by the owner in [Change 0005](../changes/0005-feasibility-spike-decision.md) ("adjust"): in the spike it lost data and drifted.

- A change to the requirements is built as a change to the app as it is, with its memory and technology state (M5-02.R6). `apply` receives the previous model, the new model and the technology state, never the new model alone.
- The **technology state** is kept in the app repository, in the adapter's own area, in a format the adapter owns and versions. The core stores it and hands it back. It never reads inside it, and it never goes into the requirements.
- **Rebuilding** from nothing (a lost app, or a new technology) is an informed choice, with a declared conversion as one option. Without one, the rebuild is refused and an informer raised.

## Decision 4: versioning, pinning and swapping

*Alternatives:* date-based versions (for example `2026.12`), or floating to the latest version. Semantic versioning is recommended because it tells an owner whether an upgrade can break an app, which is what the informer needs; floating is ruled out by pinning (M2-08, Change 0005).

- **Adapters use semantic versioning.** A major version means existing apps may need a conversion or a requirement may no longer be met; a minor version adds without breaking; a patch fixes.
- **The manifest declares** which protocol, capability contract and requirements-language versions it supports. The core refuses a combination that isn't declared, and raises an informer.
- **The suite pins** each adapter, by exact version and integrity hash, with its toolchain. Apps inherit the pins (M2-07, M2-08). Upgrading an adapter is a Change to the suite. A major upgrade raises an informer for each app it affects.
- **Swapping** an adapter is one change to the profile's binding for that capability (M4-03.R1). For a new app, nothing else changes. For an existing app with data, the swap is a rebuild on the new technology, so it is an informed choice with a declared conversion. In both cases **no requirement changes**: the swap test (M5-09) checks the requirements are byte-for-byte the same.
- The core finds adapters only through the profile's capability bindings. It never names an adapter.

## Example: one requirement, two adapters (M0-02.R2, M0-02.R3)

The Actor requirement from [ADR 0002](0002-requirements-language.md), with its rule "no two actors have the same name, ignoring upper and lower case" and its need "the second save never quietly overwrites the first". Both reference profiles bind the **storage** capability: profile A to a .NET adapter wrapping an object-relational mapper over a relational database, and profile B to an adapter **written in TypeScript, running on Node.js**, keeping data in files. Neither is a default (exception E3). Both run **out of process**, as separate programs.

The core sends both the same request:

```json
{ "protocol": "1.0", "capability": "storage", "operation": "apply",
  "input": { "previousModel": null, "model": { "...": "the Actor model from ADR 0002" }, "technologyState": null } }
```

Profile A's adapter, a .NET program, answers:

```json
{ "status": "done",
  "result": {
    "filesChanged": ["Data/Actor.cs", "Data/AppDbContext.cs", "Data/Migrations/0001_AddActor.cs"],
    "technologyState": { "format": "a-storage/1", "schemaVersion": 1,
      "migrations": ["0001_AddActor"],
      "notes": { "actor.name": "unique index on an upper-case copy of the name",
                 "NEED-same-thing": "row version on each actor" } } },
  "informers": [] }
```

Profile B's adapter, a TypeScript program, answers:

```json
{ "status": "done",
  "result": {
    "filesChanged": ["src/store/actors.ts", "src/store/format.ts"],
    "technologyState": { "format": "b-storage/1", "dataFormatVersion": 1,
      "notes": { "actor.name": "lower-case comparison on save",
                 "NEED-same-thing": "version counter on each actor, checked on save" } } },
  "informers": [] }
```

The requirement is the same in both. Each adapter meets it with its own technology's mechanisms, and records them in its own technology state, where they stay. If the requirement later asked for many simultaneous writers beyond profile B's declared limit, B's `assess` would return `needs-choice` with an informer, and A's would not (M4-03.V2).

## Consequences

- **M4-03** writes the manifest and protocol schemas under `contracts/adapter/`, the storage capability under `contracts/capabilities/`, the two reference storage adapters, and the guide for writing an adapter in any language (M4-03.R3).
- **M4-02** builds migrations and declared conversions through `apply` and `convert`.
- **M3-09** gives `needs-choice` its informer format and routing. **M5-02** drives `assess` and `apply` while building, and stops on `needs-choice`.
- **M5-04** uses each adapter's declared test interface and nothing else, and `inventory` for the structural comparison.
- **M2-08** pins adapters with their toolchains and integrity hashes. **M3-04** (AI provider abstraction) uses this same mechanism for the AI provider capability.
- **The core stays thin.** It reads manifests, runs programs, routes informers and stores technology state. It never knows how a technology works.
