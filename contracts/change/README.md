# The Change record contract (`change/1`)

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M2-06 / M2-06.T1 (Quorfee/Quorfee#105)
- **Implements:** [M2-06.R1](../../backlog/features/M2-06.md#m2-06r1-every-change-to-a-profile-or-rule-is-recorded); the purge and `salt`, [M2-09.R2](../../backlog/features/M2-09.md#m2-09r2-a-purge-is-gated-and-recorded-without-repeating-what-it-removed) (M2-09.T1, [ADR 0013](../../decisions/0013-purging-recorded-history.md))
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
| `purge`, `purge-described` | *Only on a purge* ([below](#a-purge)). The kind of information purged, `credential`, `personal`, `confidential` or `other`, and what it was in the requester's own words, never the information itself. Each needs the other |
| `salt` | *Optional in the schema, written by the core at every step from M2-09.T2.* A random value, 32 lower-case hexadecimal characters, new at every step, so the decision log's hash of this version can't be used to test a guess at anything purged from it later ([decision contract](../decision/README.md)) |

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

## A purge

When a credential, someone's personal details or confidential business news is written into a suite by accident, a **purge** removes it from everything the suite holds, history included ([M2-09](../../backlog/features/M2-09.md), [ADR 0013](../../decisions/0013-purging-recorded-history.md)). A purge is a Change like any other: proposed, then approved or rejected at its gate, or withdrawn. It carries `purge` and `purge-described`. Approving it can't apply it, because the core never keeps what is to be purged: once it is approved, whoever has the text applies it, in a step of its own, as a suite update is taken once its offer is approved ([command line contract](../cli/README.md)).

Its record says what kind of information was purged, in the requester's own words (`purge-described`), where it was (`affects`, and the body), who asked, who approved, when and why. It never holds the information, nor anything from which it could be rebuilt, such as a hash of it (M2-09.R2).

### Rules for a purge

These come in addition to the rules above. M2-09.T2 enforces them:

1. **The record holds none of what it purges.** Not in its title, `why`, `purge-described`, `affects`, `builds-on` or body. The core is given what to purge when the purge is proposed, and again when it is applied, and keeps it neither time; both times it refuses a record holding it, or any run of three or more of its words in a row, ignoring case, spacing and punctuation.
2. **The gate is the responsibility the profile names for purges.** Until M3-10 writes gates into the profile, it is `approve-suite-change` in a suite and `approve-app-change` in an app, and only the owner may approve, so the record's `decided-by` is the owner (M2-09.R2).
3. **`affects` names every file it purges** in the current files, by its path after the purge, and every Change and decision record whose current version or any earlier one held what is purged. A file whose own name held it is renamed by the purge, and named by its new path.
4. **Applying it, once approved, is one step:** the current files with what is purged replaced by `[purged]`; a `purged` step in the decision log for every record `affects` names ([decision contract](../decision/README.md)); then the repository's `purge` for the history ([repository capability](../capabilities/repository/README.md#purging-optional)), or an informer where the adapter doesn't offer it. With what is purged, the core purges anything Quorfee itself derived from a version that held it: each such version's `salt`, and each hash written of it or over it, such as in an inherited copy's stamp.
5. **Inherited copies and app memory are purged in the same step.** Each app repository the purge reaches records it as a purge Change of its own, approved by the same approval and applied with it, whose `builds-on` names the suite's.
6. **What it can't reach is told.** An informer names each place that may still hold it, and what can be done. Where `purge` is `credential`, it says the credential must be replaced, since purging it doesn't make it safe again. A purge that left a copy is never reported as a success (M2-09.R3).
7. **A purge record can itself be purged**, by a later purge, like any other record.

## Worked examples

[`0001-add-a-review-rule`](examples/0001-add-a-review-rule.md) is approved; [`0002-weekly-publishing`](examples/0002-weekly-publishing.md) is waiting at its gate. Both are steps in the [example log](../decision/examples/log.jsonl). The people, rule and responsibility in them are illustrative.

A purge, with salts and its `purged` step, is in the decision contract's [purge example](../decision/examples/purge/): [Change 0001](../decision/examples/purge/changes/0001-plan-next-years-office-moves.md) after a sentence was purged from it, and [Change 0002](../decision/examples/purge/changes/0002-purge-information-revealed-by-accident.md), the purge.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **Ids are numbers, not kebab ids**, as Quorfee's own `changes/` and `decisions/` already are: they give the order Changes were made in, which people read by. ADR 0004's kebab ids are for things named by people, such as roles; this is the one exception, and the file's slug carries the name.
2. **No `applied` status.** Approving a Change applies it in the same step (M2-06.T2), so a record never says approved while its files say otherwise. *Except, since M2-09.T1, a purge*, which is applied after it is approved, because the core never keeps the text it needs; the log's `purged` steps show it was applied ([decision contract](../decision/README.md)), and until they are written, `quorfee check` reports an approved purge not yet applied.
3. **`title` and `why` are one line each** so the CLI and chat can list Changes without reading bodies (M2-06.R1's queries).
4. **People are named as the profile names them**, as free text, until the profile contract (M2-02) settles how a person or an AI role is referred to. Then a minor version can narrow the field.
5. **`affects` is required** so the check in rule 5 can be done without reading the body.
6. **`drafted-by` and `builds-on` are optional** to match what Quorfee's own provisional records already say, so they move to `change/1` without losing anything.
7. **A purge is a Change, not a kind of record of its own** (M2-09.T1, [ADR 0013](../../decisions/0013-purging-recorded-history.md)): it is asked for, gated, approved and logged like every other Change, so the commands, the log and the checks already there carry it. Two optional fields say it is one.
8. **`purge` and `purge-described` are flat fields**, not one nested block, so they keep to the flat front matter every record already uses.
9. **The three-word rule** (purge rule 1): M2-09.V1 asks that a purge record hold no part of what it purged. A single shared word is unavoidable in plain language, so the core refuses three words in a row, and any of it that is a single unbroken token, such as a credential.
10. **The salt is in the record**, not the log: the log is never rewritten, but the record's earlier versions are purged with what they held, so the salt that made each earlier hash untestable goes with them.
11. **Until M3-10, only the owner approves a purge**, through the gate that already governs the files it touches, because a purge removes history and the spec gives the owner that gate (M2-09.R2). M3-10 can name a responsibility of its own for it in the profile.
