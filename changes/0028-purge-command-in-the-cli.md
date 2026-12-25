# Change 0028: The purge command, and purged steps in the command line and tool server contracts

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, for M2-09.T2 (Quorfee/Quorfee#284).
- **Kind:** Two contracts changed, by optional additions: the command line contract (`cli/1`) and the tool server contract (`tool-server/1`). The decision contract gains one sentence on what applying a purge writes, and its purge example gains that entry. The decision log schema `decision-log/2`, which [Change 0027](0027-purge-in-the-repository-change-and-decision-log-contracts.md) added beside `/1`, becomes the one at `contracts/decision/decision-log.schema.json`, and `/1` moves to `contracts/decision/v1/`, as Change 0027 said it would. No Vision document changes. No Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, 21 December 2026, asking to start M2-09; under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`), working M2-09.T2
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** [Change 0027](0027-purge-in-the-repository-change-and-decision-log-contracts.md) and [ADR 0013](../decisions/0013-purging-recorded-history.md)

> This record's format is provisional, as Change 0018's is.

## What was raised

Change 0027 defined what a purge is in the contracts: the repository capability's optional `purge`, a purge Change, and the log's `purged` step. M2-09.T2 builds it in the core, so the command line needs a way to propose and apply one, and what `log` and `log.query` show needs the new step.

## What changes

1. **[The command line contract](../contracts/cli/README.md)** (`cli/1`, [schema](../contracts/cli/cli.schema.json)):
   - A new command, `purge`. `--propose --kind <kind> --described "<words>" [--why "<text>"]` reads the text to purge from standard input, finds it in the suite, its apps and their history, and proposes a Change titled `Purge information revealed by accident` through `approve-suite-change`. Once it is approved, `--apply <id>`, given the text again on standard input, purges it from the files, logs the `purged` steps, records them, asks each adapter to purge its history, and raises an informer for every place left.
   - `check` reports an approved purge not yet applied (`purge-not-applied`).
   - What `--json` writes gains `purge` in `command`, `places` (from `purge`), `informers` from `purge --apply`, a Change's `purge` and `purgeDescribed`, and, in `log`'s entries, the event `purged` and its `change`. An entry's `path` is now found by the record's kind and id.
   - Recorded decisions 31 to 34.
2. **[The tool server contract](../contracts/tool-server/README.md)** (`tool-server/1`, [schema](../contracts/tool-server/tool-server.schema.json)): `log.query`'s entries and a Change gain the same fields as on the command line. Recorded decision 12: purging has no tool.
3. **[The decision contract](../contracts/decision/README.md)**, rule 10: the last `purged` entry of a purge is the purge's own Change's, which marks it applied. The [purge example](../contracts/decision/examples/purge/) gains it.
4. **The decision log schemas swap folders**: `decision-log/2` at `contracts/decision/decision-log.schema.json`, `decision-log/1` at `contracts/decision/v1/decision-log.schema.json`. The core embeds both, since a log begun in `/1` keeps its lines.

## Why this shape

- **The text comes on standard input, twice.** A flag would leave it in the shell's history and the list of processes. Keeping it between proposing and applying would be one more copy to purge. So whoever applies the purge gives it again.
- **No tool for purging.** A tool call would carry the text through the caller, often an AI provider, whose copy no purge reaches.
- **The purge's own Change is marked applied by a `purged` step**, since applying the purge rewrites its record (with a new salt) anyway, so the log alone says whether an approved purge has run.
