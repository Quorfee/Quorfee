# Change 0016: The command line contract gains the `decision` command

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, the one for M2-06.T3 (Quorfee/Quorfee#269).
- **Kind:** A contract extended by a minor addition that every existing caller can ignore: the command line contract (`cli/1`). No Vision document changes, and no Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, 18 December 2026: M2-06.T3 itself (started at the owner's word), under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`), working M2-06.T3
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** M2-06.R4 and M2-06.V4 (Quorfee/Quorfee#268), M2-06.T3 (Quorfee/Quorfee#269), Change 0015

> This record's format is provisional. Quorfee's own records move to the `change/1` format of [contracts/change](../contracts/change/README.md) through a later Change, which this one doesn't attempt.

## What was raised

M2-06.R4 asks for governance and architecture decisions to be proposed, accepted or rejected, and superseded from the command line, each step recorded in the decision log, and queryable from the command line and chat. Querying already works through `quorfee log` and the `log.query` tool, which cover every record in the log. Writing decisions needs a command, and the command line is defined by its contract.

## What changes

[The command line contract](../contracts/cli/README.md) (`cli/1`, [schema](../contracts/cli/cli.schema.json)):

- a command, `decision`, which proposes a decision or accepts or rejects one, with its flags in the contract's `decision` section;
- an optional result field, `decision`, and `decision` in the `command` field's values;
- decisions 12 and 13 in its "Decisions made beyond the requirements".

The tool server contract doesn't change: `log.query` already finds decisions.

## Why this shape

- **A minor addition, not a new major version.** A command and an optional result field are things a caller that doesn't know them can ignore, as the contract says of its output. `cli/1` keeps its name.
- **Superseding happens on accepting.** A proposed decision names what it would replace, and the old decisions stay in force until it is accepted, so the decision contract's rule 8 holds at every step and no separate supersede command is needed.
- **No chat tool for deciding.** As for Changes (the tool server contract's decision 9), deciding through chat waits for the hook to check that the caller holds the gate's responsibility (M3-01.T5).
- **In the same pull request as the code**, so the contract and the program never disagree.
