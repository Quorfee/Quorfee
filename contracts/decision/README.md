# The decision record and decision log contracts (`decision/1`, `decision-log/1`)

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M2-06 / M2-06.T1 (Quorfee/Quorfee#105)
- **Implements:** [M2-06.R1](../../backlog/features/M2-06.md#m2-06r1-every-change-to-a-profile-or-rule-is-recorded), and the format [M2-06.R2](../../backlog/features/M2-06.md#m2-06r2-the-decision-log-is-tamper-evident) needs; M2-06.T2 builds the log and its checks
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Format decided by:** [ADR 0004](../../decisions/0004-document-formats.md) (Markdown with front matter for records; JSON, hashed over canonical JSON, for the index), placed by [ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)
- **Schemas:** [`decision.schema.json`](decision.schema.json) for a record's front matter, and [`decision-log.schema.json`](decision-log.schema.json) for one entry of the log (JSON Schema, draft 2020-12). **Worked examples:** [`examples/`](examples/)

The **decision log** is the record of how a suite, or an app, is governed: its governance and architecture decisions, and every step of every Change. It is plain text in the repository it governs, append-only and tamper-evident (M2-06.R1, R2). It has two parts:

- **Decision records**, one Markdown file each, in `decisions/` ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)).
- **The log**, `decisions/log.jsonl`: one line for every step of every decision record and Change record, each line holding the hash of the record just after the step and the hash of the line before. It is the "tamper-evident index" ADR 0009 places in `decisions/`.

An app's memory is not part of it ([memory contract](../memory/README.md)).

## The decision record

Markdown with a front matter block, checked by [`decision.schema.json`](decision.schema.json). One file per decision, named `<id>-<slug>.md`.

| Field | What it holds |
|---|---|
| `format` | Always `decision/1` for this version of the contract |
| `id` | The decision's number: at least four digits, such as `0001`, quoted so it stays text |
| `title` | What was decided, in one line of plain words |
| `status` | `proposed`, `accepted`, `rejected`, or `superseded` by a later decision |
| `drafted-by` | *Optional.* Who wrote it: a person, or the role an AI session acted for |
| `decided-by`, `decided-on` | Who accepted or rejected it, and when. Required once decided, refused while `proposed` |
| `gate` | The id of the responsibility whose holder decides it |
| `change` | *Optional.* The id of the Change it came through |
| `supersedes` | *Optional.* The ids of the decisions it replaces |
| `superseded-by` | The id of the decision that replaced it. Required when `superseded`, refused otherwise |

The body is for people: context, the options, the decision and what follows from it. Nothing in it is read by a machine.

## The log

`decisions/log.jsonl` is a text file of lines, each line ending with a line feed. Each line is one entry, checked by [`decision-log.schema.json`](decision-log.schema.json) and written in canonical JSON ([RFC 8785](https://www.rfc-editor.org/rfc/rfc8785), as [ADR 0004](../../decisions/0004-document-formats.md) decision 3 asks of files only machines read), so the same entry is always the same bytes.

| Field | What it holds |
|---|---|
| `format` | Always `decision-log/1` |
| `seq` | The entry's place: `1` for the first, then one more each time |
| `time` | When the step was taken, in UTC to the second: `2026-11-04T14:00:00Z` |
| `record` | `change` or `decision` |
| `id`, `path` | The record's id, and its file as a path from the repository's root |
| `event` | The record's status after the step: a Change's `proposed`, `approved`, `rejected` or `withdrawn`; a decision's `proposed`, `accepted`, `rejected` or `superseded` |
| `by` | Who took the step, as the profile names them |
| `sha256` | The SHA-256 of the record file just after the step, with each CRLF line ending read as LF |
| `previous` | The SHA-256 of the line before, as UTF-8 bytes without its line feed; `null` for the first entry only |

### What it shows

M2-06.T2 verifies the log, and reports each of these by line and entry:

- **An entry edited**: the next line's `previous` no longer matches. To hide it, every later line would have to be rewritten too, which rule 1 below shows.
- **An entry deleted**: a gap in `seq`, and a broken `previous`.
- **Entries reordered or inserted**: `seq` out of order, and broken `previous` hashes.
- **A record edited outside a Change**: its file no longer matches the `sha256` of its last entry, or its `status` isn't that entry's `event`.
- **A record never logged**: a Change or decision record with no entry, or an entry whose record is gone.

### Rules the schemas can't express

M2-06.T2 enforces these, naming the file and what to do:

1. **The log only ever grows at its end.** Every later version of the file starts with every line of the earlier one, byte for byte. The repository's history keeps the earlier versions ([ADR 0010](../../decisions/0010-repository-capability.md)), so this shows a rewritten or truncated log, including a change to its last line, which no later line protects.
2. **Each line is canonical JSON**, ends with a line feed, and has no carriage return.
3. **`seq` runs from 1 with no gaps, and each `previous` is the hash of the line before.**
4. **Each record's last entry matches it**: its `sha256` is the record file's hash, and its `event` the record's `status`.
5. **Every Change and decision record has at least one entry**, and every entry's `path` is a record that exists.
6. **Steps follow the status order**: a record's first entry is `proposed`; a decision's `accepted` can be followed only by `superseded`; and a Change's `approved`, `rejected` and `withdrawn`, and a decision's `rejected` and `superseded`, are final.
7. **`time` never goes backwards** from one entry to the next.
8. **A decision's `supersedes` and the `superseded-by` of the decisions it names agree**, and superseding one adds a `superseded` entry for it in the same step.
9. **Unknown fields are refused in a log entry**, unlike in a record, since an entry's bytes are hashed. A new field is a new major version of `decision-log`.

How M2-06.T2 enforces them: `quorfee log`, and the `log.query` tool, check rules 2 to 9 every time they read the log, and rule 1 against an earlier copy given with `--against`, since the core reads no version control ([ADR 0010](../../decisions/0010-repository-capability.md)): a suite's pipeline passes the copy from its last release or main line. `quorfee decision` (M2-06.T3) keeps rule 8: accepting a decision that supersedes others makes each of them `superseded`, with `superseded-by`, in the same step, with an entry for each. `supersedes` and `superseded-by` are checked to agree once the decision naming them is accepted; while it is only proposed, the decisions it names are still in force. Every step `quorfee change` takes is refused while the log doesn't verify.

## Worked examples

Two decisions, [`0001`](examples/0001-plain-text-records.md) superseded by [`0002`](examples/0002-plain-text-records-by-year.md), and the [example log](examples/log.jsonl), whose eight entries record every step of those two and of the two [example Changes](../change/examples/). In the examples, paths are from the root of Quorfee's repository, since that is where the files are. The people and responsibilities in them are illustrative.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **The log is JSON Lines, one canonical entry per line.** Appending is adding a line, so the log never has to be rewritten and Git shows each step as one added line. One JSON document holding an array would be rewritten on every step.
2. **A hash chain, not signatures.** It shows tampering with nothing but SHA-256 and the repository's own history, so it needs no keys and no paid service ([ETHOS.md](../../ETHOS.md)). Signing entries could be added later as a new optional field in a new major version.
3. **One log for Changes and decisions**, so one chain covers every governance step in the repository.
4. **Record hashes read CRLF as LF**, so a record checked out on Windows with CRLF line endings still matches.
5. **A step's entry and the record's change are made together**, in the same commit, by M2-06.T2's commands. *Amended by M2-07.T5:* the commands now record them as one change through the suite's repository adapter, and an approved Change's files with them ([command line contract](../cli/README.md)).
6. **Ids are numbers**, as for Changes ([change contract](../change/README.md), decision 1).
7. **Where an app keeps its log is open.** ADR 0009 gives an app `changes/` but no `decisions/`. This contract proposes `decisions/log.jsonl` in an app too, with any app-level decision records beside it; that needs ADR 0009 amended through a Change (see the pull request's informers).
