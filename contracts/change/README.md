# The Change record contract (`change/1`)

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M2-06 / M2-06.T1 (Quorfee/Quorfee#105)
- **Implements:** [M2-06.R1](../../backlog/features/M2-06.md#m2-06r1-every-change-to-a-profile-or-rule-is-recorded)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Format decided by:** [ADR 0004](../../decisions/0004-document-formats.md) (Markdown with front matter), placed by [ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)
- **Schema:** [`change.schema.json`](change.schema.json) (JSON Schema, draft 2020-12), for the front matter. **Worked examples:** [`examples/`](examples/)

A **Change** is the only way a profile, a rule or any other governed file changes: someone asks, the holder of the gate's responsibility decides, and the record keeps what changed, why, who asked and who decided (M2-06.R1). Each step of a Change is also an entry in the decision log ([decision contract](../decision/README.md)), which makes the record tamper-evident.

A suite's Change records are in its `changes/` folder, and an app's in the app's own `changes/` folder ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)). An app doesn't inherit the suite's.

## The document

Markdown with a front matter block ([ADR 0004](../../decisions/0004-document-formats.md), decision 1), checked by [`change.schema.json`](change.schema.json). One file per Change, named `<id>-<slug>.md`, such as `0001-add-a-review-rule.md`.

| Field | What it holds |
|---|---|
| `format` | Always `change/1` for this version of the contract |
| `id` | The Change's number: at least four digits, such as `0001`, quoted so it stays text |
| `title` | What changes, in one line of plain words |
| `why` | Why, in one line. The body says more |
| `status` | `proposed`, `approved`, `rejected` or `withdrawn` |
| `requested-by`, `requested-on` | Who asked, as the profile names them, and the date (`YYYY-MM-DD`) |
| `drafted-by` | *Optional.* Who wrote the record, if someone else: a person, or the role an AI session acted for |
| `decided-by`, `decided-on` | Who approved or rejected it, and when. Required once it is `approved` or `rejected`, and refused before |
| `gate` | The id of the responsibility whose holder decides, such as `approve-suite-change` or `approve-app-change` |
| `affects` | The files it adds, alters or removes, as paths from the repository's root, at least one |
| `builds-on` | *Optional.* What it follows from: other Changes, decisions, Features or Tasks |

The body is for people: what changes, why, and anything whoever decides should weigh. Nothing in it is read by a machine.

### Status

`proposed` → `approved` or `rejected` at the gate, or → `withdrawn` by whoever asked, before a decision. A Change is applied in the same step that approves it, so there is no separate `applied`: the files it lists are changed when it is approved, and not before. `approved`, `rejected` and `withdrawn` are final. Changing one's mind is a new Change.

### Rules the schema can't express

M2-06.T2 enforces these, naming the file and what to do:

1. **The file is named after its id**: `<id>-<slug>.md`, the slug in lower-case kebab case.
2. **Ids are given in order and never reused**, within the repository: the next Change takes the next number.
3. **The gate names a responsibility in the catalogue**, and `decided-by` held that responsibility in the profile on `decided-on`. Who holds it comes from the profile, never from the record (M3-01.R3).
4. **Every step is in the decision log.** Proposing, approving, rejecting or withdrawing a Change adds one entry to the log ([decision contract](../decision/README.md)), and the record's `status` is always the event of its last entry.
5. **A governed file changes only through an approved Change listing it in `affects`.** A profile or rule changed with no Change is reported by `quorfee check`.
6. **`decided-on` is not before `requested-on`.**
7. **Unknown fields are ignored** by a reader, so a later minor version can add optional fields. A new major version changes `format`.

How M2-06.T2 enforces them, in the core's `quorfee change` and `quorfee log` ([command line contract](../cli/README.md)): rules 1, 2, 4 and 6 are checked by `quorfee log` and before every step; rule 3's first half is checked when a Change is proposed, and its second half, who held the responsibility, waits for the profile to say who holds each one (M2-02); rule 5 is reported by `quorfee check` (M2-04). Rule 7: a step changes only the lines it must, so a field it doesn't know is kept.

The front matter keeps to ADR 0004's safe subset of YAML.

## Worked examples

[`0001-add-a-review-rule`](examples/0001-add-a-review-rule.md) is approved; [`0002-weekly-publishing`](examples/0002-weekly-publishing.md) is waiting at its gate. Both are steps in the [example log](../decision/examples/log.jsonl). The people, rule and responsibility in them are illustrative.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **Ids are numbers, not kebab ids**, as Quorfee's own `changes/` and `decisions/` already are: they give the order Changes were made in, which people read by. ADR 0004's kebab ids are for things named by people, such as roles; this is the one exception, and the file's slug carries the name.
2. **No `applied` status.** Approving a Change applies it in the same step (M2-06.T2), so a record never says approved while its files say otherwise.
3. **`title` and `why` are one line each** so the CLI and chat can list Changes without reading bodies (M2-06.R1's queries).
4. **People are named as the profile names them**, as free text, until the profile contract (M2-02) settles how a person or an AI role is referred to. Then a minor version can narrow the field.
5. **`affects` is required** so the check in rule 5 can be done without reading the body.
6. **`drafted-by` and `builds-on` are optional** to match what Quorfee's own provisional records already say, so they move to `change/1` without losing anything.
