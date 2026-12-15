# The suite description contract (`suite/1`)

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M1-02 / M1-02.T1 (Quorfee/Quorfee#98), as the owner chose on 15 December 2026: a minimal contract now, which M2-07 extends.
- **Implements:** [M1-02.R1](../../backlog/features/M1-02.md#m1-02r1-a-project-can-be-initialised-inspected-and-upgraded-from-the-command-line-on-every-major-desktop-os)
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`)
- **Schema:** [`suite.schema.json`](suite.schema.json) (JSON Schema, draft 2020-12), for the front matter. **Worked example:** [`examples/suite.md`](examples/suite.md)

Every suite repository has a `suite.md` at its root ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)). It says which suite this is, what it is called, and which suite version it is at. `quorfee init` writes it, and `quorfee status` reads it.

## The document

Markdown with a front matter block ([ADR 0004](../../decisions/0004-document-formats.md), decision 1), checked by [`suite.schema.json`](suite.schema.json).

| Field | What it holds |
|---|---|
| `format` | Always `suite/1` for this version of the contract |
| `id` | The suite's id: lower-case kebab case, at most 64 characters ([ADR 0004](../../decisions/0004-document-formats.md), decision 4) |
| `name` | The suite's name as people see it: one line, at most 200 characters |
| `version` | The current suite version, in [semantic versioning 2.0.0](https://semver.org/spec/v2.0.0.html). A new suite starts at `0.1.0` |

The body is for people: what the suite is for. Nothing in it is read by a machine.

### Rules the schema can't express

1. **The id never changes.** Renaming the suite changes its `name`, not its `id`.
2. **The version only moves forward**, and only through a suite-level Change. Apps record the suite version they are on, so a version is never reused for different suite files ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)).
3. **Unknown fields are ignored** by a reader, so a later minor version can add optional fields. A new major version changes `format`.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **Only the three fields ADR 0009 names, for now.** What the suite is for is written in the body for people. M2-07 adds what its inheritance needs as optional fields, in minor versions.
2. **A new suite starts at version `0.1.0`**, the usual first version in semantic versioning, before anything has been released.
3. **Strings are quoted in the front matter `quorfee init` writes**, so an id such as `null` or `no` can't be read as something else ([ADR 0004](../../decisions/0004-document-formats.md), decision 1). `format` is left unquoted, as ADR 0004's examples write it.
