# ADR 0004: Document formats, schemas and ids

- **Status:** Accepted by the owner on 14 December 2026. The pull request that added it (Quorfee/Quorfee#215) was merged, and the owner confirmed acceptance.
- **Feature / Task:** M0-02 / M0-02.T3 (Quorfee/Quorfee#87)
- **Implements:** [M0-02.R1](../backlog/features/M0-02.md#m0-02r1-every-core-choice-is-an-owner-accepted-decision-with-options), [M0-02.R3](../backlog/features/M0-02.md#m0-02r3-quorfees-implementation-language-stays-inside-its-core)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Gate:** owner (needs owner approval: yes)
- **Layer:** Contracts
- **Inputs:** [Change 0001](../changes/0001-suite-repository.md) (Markdown with a declared structure), [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md) ("Plain text that people and machines both read"), [LAYERS.md](../LAYERS.md) rule 1
- **Related:** [ADR 0002](0002-requirements-language.md) (requirements, which add their own body structure), [ADR 0005](0005-roles-and-responsibilities-format.md) (roles), [ADR 0009](0009-suite-and-app-repository-layouts.md) (where each document lives)

## Context

Quorfee's contracts are plain, open formats with schemas, never types in the core's language ([LAYERS.md](../LAYERS.md)). Most of what a suite holds is read and written by people and AI roles alike: profiles, rules, roles, responsibilities, skills, workflows, change records, decisions and issues. Some of it is read only by machines: pins, integrity records, adapter messages, technology state.

Change 0001 set the direction: **Markdown for documents people read and write, with a declared structure and a schema for every part a machine checks; YAML or JSON with a schema where only machines read.** This record makes that exact.

## Decision 1: documents people read and write

### Options

| Option | For | Against |
|---|---|---|
| **A. Markdown with a YAML front matter block for the fields a machine checks** *(recommended)* | One file holds both the checked fields and the prose that explains them. Front matter is a widely used convention: editors, renderers and static-site tools in every language read it, and many hosting services show it as a table. The fields are separated cleanly from the prose, so reading them is exact. | YAML has known traps (unquoted `no` read as false, tabs, anchors). People can break the block; the check must say exactly where. |
| **B. Markdown with field lines in the body** (`- **Status:** Proposed`), as Quorfee's own backlog and records do today | Reads naturally; nothing hidden. | No standard way to read it: every reader must agree on the bold-label convention, and nested values (a list of gates, each with a holder) don't fit. |
| **C. Separate files: YAML or JSON for fields, Markdown for prose** | Each part is simple. | Two files to keep in step for one thing, which [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md) set out to avoid. |
| **D. A typed configuration language** (for example CUE, Pkl, Dhall or KDL) | Strong checking, and less repetition. | One more language every owner and contributor must learn, with fewer readers across languages. Not plain Markdown. |

### Recommendation: Option A

- **Front matter** holds the fields a machine checks. It always starts with `format: <kind>/<major version>`, for example `format: role/1`, so the core knows which schema applies.
- **The body** is Markdown for people. Where a kind of document has structured parts in its body (requirements' detail tables and ids, [ADR 0002](0002-requirements-language.md)), its contract declares them: named headings and tables, each with an id. The core reads them into the document's model, and the schema checks the model. Nothing else in the body is read by a machine.
- **YAML is restricted to a safe subset**: YAML 1.2, the core schema only, no anchors, aliases, tags or multiple documents, and strings quoted wherever they could be read as something else. `quorfee check` refuses anything outside the subset, with the line and a fix.
- **Kinds that are Markdown with front matter:** profile, rule, role, responsibility, skill, workflow, theme, change record, decision record, informer, app memory decisions, app description, backlog Feature and Task, and requirements.

## Decision 2: files only machines read

*Alternatives:* YAML for these too, for one format everywhere. Rejected: YAML has several readings of the same text, and hashes must be identical in every language. No other alternative is worth an owner's attention.

- **JSON**, with a schema, for files that only machines read and write: pins and their integrity hashes, the inherited-copy stamp, the bundle stamp, the decision log's tamper-evident index, adapter protocol messages ([ADR 0003](0003-adapter-mechanism.md)), the requirements model ([ADR 0002](0002-requirements-language.md)), and adapters' technology state.
- **Hashes are taken over canonical JSON** (RFC 8785, the JSON Canonicalization Scheme), so every implementation in every language gets the same hash from the same content.
- YAML is not used for machine-only files: JSON has one reading, everywhere.

## Decision 3: the schema language

| Option | For | Against |
|---|---|---|
| **A. JSON Schema, draft 2020-12** *(recommended)* | An open specification with validators in every major language. Works for JSON, and for YAML front matter once read. Already what chat tool servers use for tool definitions. | Verbose. Some cross-field rules (such as "a pair listed on both sides") need code in the check. |
| **B. A typed configuration language's own schemas** (for example CUE) | More expressive. | Ties every contract to one tool's ecosystem. |
| **C. Quorfee's own schema notation** | Fits exactly. | Reinvents something that exists, and every adapter author would need Quorfee's tool to check their work. |

**Recommendation: A.** Every contract is a JSON Schema under `contracts/` ([ADR 0008](0008-quorfee-repository-layout.md)). Rules a schema can't express are written in the contract's own document, in plain words, and checked by `quorfee check`.

## Decision 4: ids

*Alternatives:* generated ids (for example random or numbered), which never clash but mean nothing to people reading a gate or a profile; or free-form names, which change when wording changes. Readable, fixed ids are recommended.

- **Ids that are shared across files**, such as roles, responsibilities, skills, capabilities, workflows, rules, apps and suites, are lower-case kebab case: letters `a` to `z`, digits and single hyphens, starting with a letter, at most 64 characters. For example `business-analyst`, `approve-security`, `storage`.
- **Adapter ids** carry their publisher, so independently written adapters can't collide: `<publisher>/<name>`, each part following the rule above. Quorfee's reference adapters use the publisher `quorfee`.
- **Ids inside one document**, such as a requirement's things, details and rules, follow that document's contract (M4-01 for requirements).
- **An id is never reused** for something else, and never changes. Renaming what people see changes its name, not its id. Retiring something keeps its id reserved.
- **Responsibility ids name an action and its object** (`approve-security`, `derive-tests`). **Role ids name the role** (`security-officer`). [ADR 0005](0005-roles-and-responsibilities-format.md) has the detail.

## Decision 5: versions of formats

*Alternatives:* one version for all of Quorfee's formats together. Rejected: a change to one kind would force every file of every kind to be re-stamped.

- Each kind of document has its own format version, in its `format` field. A minor change (a new optional field) needs no change to existing files. A major change comes with a migration that `quorfee upgrade` runs, through a Change.
- A file in a format version the core doesn't know is refused with an informer, never guessed at.

## Quorfee's own existing documents

Quorfee's own backlog, change records and decision records use field lines today (Option B). They move to front matter when the check for their kind lands (M2-06 for change and decision records), through a Change, not before. Until then they are read by people only, and nothing changes.

## Consequences

- **M1-01** publishes the schemas in the bundle. **M2-02, M2-04, M2-06, M3-01, M3-02, M3-03 and M4-01** each write their kind's contract to these rules.
- **`quorfee check`** validates front matter and declared body structure against the schemas, refuses unsafe YAML, and names the file, line and fix.
- **Anyone, in any language,** can read and validate every Quorfee document with a YAML reader, a Markdown reader and a JSON Schema validator. None of them needs the core.
