# Change 0026: Moving a suite to another repository adapter, and informers from check

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, for M2-07.T6 (Quorfee/Quorfee#302).
- **Kind:** One contract changed, by optional additions: the command line contract (`cli/1`). The app description contract (`app/1`) gains a recorded decision, which changes no field. Nothing already valid changes meaning, except that `check` now also finds records about people saved as JSON. No Vision document changes. No Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, 21 December 2026, choosing to keep M2-07 open with a fix-up Task after the independent verification of M2-07 ([results on #18](https://github.com/Quorfee/Quorfee/issues/18#issuecomment-7910427552)); under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`), working M2-07.T6
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** [Change 0021](0021-check-command-and-apps-in-status.md), [Change 0024](0024-suite-updates-offered-to-apps.md) and [Change 0025](0025-change-and-decision-steps-recorded-through-the-adapter.md)

> This record's format is provisional, as Change 0018's is.

## What was raised

The independent Tester found:

1. `update --apply` crashed for an app inside the suite when `--repository` ended in a separator.
2. M2-07.V3's "informer raised" wasn't met: an override was a `check` problem, but no informer came out of it.
3. M2-07.R2's criterion that choosing another repository adapter later "is a suite-level Change that moves the whole history" had nothing to deliver it.
4. Live data was found only by file extension, so a member export saved as `.json` passed `check`.

## What changes

1. **[The command line contract](../contracts/cli/README.md)** (`cli/1`, [schema](../contracts/cli/cli.schema.json)):
   - A new command, `move-suite`. `--propose --repository-adapter <id>` proposes, through `approve-suite-change`, a Change titled `Move the suite to the repository adapter <id>`. Once it is approved, `--apply <id> --to <folder>` exports the whole history through the bound adapter, imports it with the chosen one in that new folder, and records the profile's `repository` binding changed there. The old repository is kept as it was.
   - `check` raises an informer for each app file with an inherited id, each inherited binding changed in the app, and each inherited copy that doesn't match its stamp. Each informer gives the limit, the options with their consequences, and a recommendation. It comes in addition to the problem, which still fails the check. `--json` writes these as `informers`.
   - `check` also finds a JSON or JSON Lines file with five or more records about people as live data, outside a `tests` folder.
   - What `--json` writes gains `informers`, `location` (from `move-suite --apply`), and `move-suite` in `command`.
   - Recorded decisions 28 and 29.
2. **Recorded decision:** what each informer from `check` recommends ([app contract](../contracts/app/README.md), decision 13).
3. **Fix with no contract change:** a folder given with a trailing separator is the same folder (core decision 77).

## Why this shape

- **The move builds a new repository in a new folder**, so nothing recorded is rewritten and a failure part-way leaves the suite whole. It is proposed and applied in two steps, like `update`, with the suite's gate between them.
- **The informer's fields are an adapter informer's**, so there is one shape in Quorfee until M3-09 writes an informer's contract.
- **Records about people are judged by their fields**, with a threshold of five, so a settings file naming the owner isn't taken for an export. Wider detection of confidential content belongs to the Idea of catching confidential text before it is recorded.
