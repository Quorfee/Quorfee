# Change 0025: Change and decision steps recorded through the repository adapter

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, for M2-07.T5 (Quorfee/Quorfee#299).
- **Kind:** Two contracts changed, by optional additions and new behaviour: the command line contract (`cli/1`) and the tool server contract (`tool-server/1`). The decision contract (`decision/1`) has one recorded decision amended, which changes no field. Nothing already valid changes meaning. No Vision document changes. No Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, 21 December 2026, saying yes to starting M2-07.T5, which was raised as informer 5 in the second pull request for M2-07.T4 and accepted when it merged; under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`), working M2-07.T5
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** [Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md), [Change 0016](0016-decision-command-in-the-cli-contract.md), [Change 0022](0022-repository-adapters-beside-quorfee.md) and [Change 0024](0024-suite-updates-offered-to-apps.md)

> This record's format is provisional, as Change 0018's is.

## What was raised

The command line contract said that, for `change` and `decision` steps, "committing is left to whoever takes the step" until the repository capability lands. It has landed (M2-07.T1 to T4), so a step's record and log entry could still sit outside the history, and an approved Change's edits could be committed apart from its approval.

## What changes

1. **[The command line contract](../contracts/cli/README.md)** (`cli/1`):
   - Each `change` and `decision` step is recorded through the repository adapter the suite binds, as one change made by whoever takes the step: its records, the log, and, on `change --approve`, the files the Change lists, as they are then. In an app inside the suite it is recorded in the suite's repository; in a standalone app, in the app's own.
   - If the adapter can't record a step, the records and the log are put back (exit 3). A suite that binds an adapter not installed here refuses the step. With no adapter bound, the step is written as before, with a notice that its history isn't kept.
   - `change` and `decision` take `--adapters`.
   - Recorded decisions 26 and 27.
2. **[The tool server contract](../contracts/tool-server/README.md)** (`tool-server/1`): `change.request` records the proposal through the adapter, as `change --propose` does.
3. **[The decision contract](../contracts/decision/README.md)**: decision 5 (a step's entry and the record's change are made together) is amended to say the commands now make them one recorded change.

## Why this shape

- **One change per step**, so the history and the decision log tell the same story step by step, and an approval and the edits it approves can't be separated.
- **The files approved are recorded as they are at approval**, so the person approving sees the edits they approve. A Change approved before its edits are made records the files unchanged, and the edits are recorded later on their own, as `update --apply` does for a suite version.
- **Refuse rather than write unrecorded when the adapter is missing**, since a step outside the history would be silently missing from it. With no adapter at all, nothing is kept anyway, and the notice says so.
