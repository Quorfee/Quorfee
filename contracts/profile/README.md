# The profile contract (`profile/1`, provisional)

- **Status:** Proposed, with the pull request that adds it, through [Change 0017](../../changes/0017-setup-interview-profile-and-interview-command.md). **Provisional:** the setup interview writes it now, and the profile's own Feature (M2-02) builds on it, as the owner chose on 18 December 2026.
- **Feature / Task:** M2-01 / M2-01.T2 (Quorfee/Quorfee#104)
- **Implements:** [M2-01.R3](../../backlog/features/M2-01.md#m2-01r3-technology-answers-become-adapters-never-requirements-and-no-technology-is-a-default), [M2-01.R4](../../backlog/features/M2-01.md#m2-01r4-the-interview-advises-starting-with-one-platform-and-records-the-rest-as-planned)
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`)
- **Format decided by:** [ADR 0004](../../decisions/0004-document-formats.md) (Markdown with front matter: the profile is a kind it lists), placed by [ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md) (`profile.md` at the suite repository's root)
- **Schema:** [`profile.schema.json`](profile.schema.json) (JSON Schema, draft 2020-12), for the front matter. **Worked example:** [`examples/profile.md`](examples/profile.md)

The **profile** is the owner's suite-level answers, captured once by the setup interview and change-controlled after that ([interview contract](../interview/README.md)). This version holds what the setup interview captures. Who fills each role, who holds each gate's responsibility, rules, governance and the pins (`pins.json`, M2-08) are added by the Features that own them, M2-02 first.

## The document

Markdown with a front matter block, checked by [`profile.schema.json`](profile.schema.json). The block can be nested, within [ADR 0004](../../decisions/0004-document-formats.md)'s safe subset of YAML.

| Field | What it holds |
|---|---|
| `format` | Always `profile/1` for this version of the contract |
| `interview` | The id of the flow that wrote it: `setup`. Absent until the setup interview has run (rule 5) |
| `owner-type` | The owner type chosen, such as `organisation` or `individual`. Present exactly when `interview` is |
| `adapters` | *Optional.* The capability bindings: for each capability, the id of the adapter chosen for it, `<publisher>/<name>` |
| `answers` | *Optional.* Every other answer, under its question's id: a list of option ids for a choice, a list of one pattern id for a workflow question, or the owner's own words |
| `planned` | *Optional.* The options wanted later, not at first, each with its `question`, its `option` and, if the owner gave one, `propose-at`: when to propose it |
| `ask-later` | *Optional.* The questions to ask again when their answers are first needed |

The body is for people. Nothing in it is read by a machine.

### Rules the schema can't express

1. **Technology is recorded only under `adapters`** (M2-01.R3). No other field, and no app's requirements, names an adapter.
2. **A question's answer is in one place**: under `adapters` (by its capability), under `answers`, or in `ask-later`. A choice whose other options are planned keeps only the options to start with under `answers`.
3. **A profile that is set up changes only through a Change.** The setup interview writes it once, and refuses to run again once it is set up.
4. **Unknown fields are ignored** by a reader, so a later minor version, or M2-02, can add optional fields. A new major version changes `format`.
5. **Before the interview, only the bindings `init` provisioned with.** `quorfee init` provisions the suite repository through a repository adapter before the profile is written (M2-07.R2), and records that binding under `adapters` in a profile with no `interview` field: a profile that isn't set up yet, holding `format` and `adapters` and nothing else. The setup interview, when it runs, keeps every binding already there, doesn't ask the questions for their capabilities, and adds the rest of the profile around it. Choosing another adapter for a bound capability later is a Change (for the repository, one that moves the whole history).

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **Written now, built on by M2-02.** M2-02 depends on M2-01, M2-06 and M2-07. So that the owner's answers are kept in the meantime, the owner chose to have the interview write `profile.md` now, with this provisional front matter, rather than keep a separate answers file or save nothing (18 December 2026, on Quorfee/Quorfee#104's work). M2-02 may add to it, or change it through a Change with a migration.
2. **Answers keyed by question id, adapters by capability**, as the [interview contract](../interview/README.md) (decision 6) left it, so the profile doesn't depend on a question's wording.
3. **A workflow pattern's id is written as a list of one**, so `answers` holds only two shapes: a list of ids, or the owner's own words.
