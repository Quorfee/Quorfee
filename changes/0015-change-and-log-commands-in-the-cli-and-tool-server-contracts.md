# Change 0015: The command line and tool server contracts gain the Change and decision log commands

- **Status:** Proposed. Requested by the owner on 18 December 2026, on Quorfee/Quorfee#266. That pull request merged the contract additions moments before this record could be added to it, so the record follows in its own pull request, and is approved when the owner approves that one. Nothing more changes: the additions it records are already in place.
- **Kind:** Two contracts extended, each by a minor addition that every existing caller can ignore: the command line contract (`cli/1`) and the tool server contract (`tool-server/1`). No Vision document changes, and no Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, on Quorfee/Quorfee#266, 18 December 2026: "Definitely a change record. It would be odd to introduce tamper checking and then use the same PR to bypass recording the fact."
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`), working M2-06.T2
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** M2-06.T2 (Quorfee/Quorfee#106), the change and decision contracts from M2-06.T1 (Quorfee/Quorfee#105), M1-02 and M1-04, which wrote the two contracts being extended

> This record's format is provisional. Quorfee's own records move to the `change/1` format of [contracts/change](../contracts/change/README.md) through a later Change, which this one doesn't attempt.

## What was raised

M2-06.T2 builds the Change record and the tamper-evident decision log, and M2-06.R1 asks for the log to be queryable from the command line and from chat. Both ways in are defined by contracts that change only through a Change. The pull request first followed M1-04's precedent, which extended `cli/1` within its Task's pull request, and asked the owner whether a Change record was wanted instead. The owner asked for one.

## What changes

1. **[The command line contract](../contracts/cli/README.md)** (`cli/1`, [schema](../contracts/cli/cli.schema.json)):
   - two commands: `change`, which proposes a Change or approves, rejects or withdraws one, and `log`, which lists the decision log's entries and verifies the log;
   - their flags, described in the contract's `change` and `log` sections;
   - two optional result fields, `change` and `entries`, and `change` and `log` in the `command` field's values;
   - decisions 9 to 11 in its "Decisions made beyond the requirements".
2. **[The tool server contract](../contracts/tool-server/README.md)** (`tool-server/1`, [schema](../contracts/tool-server/tool-server.schema.json)):
   - `change.request`, listed since M1-04 but `not-available`, is switched on, with an input schema. It proposes a Change, and the caller is whoever asks for it;
   - a new tool, `log.query`, which gives the same entries and checks as `quorfee log`;
   - the same two optional result fields, `change` and `entries`, and `log.query` in the `tool` field's values;
   - the input checks it describes (decision 8) now cover lists, `required`, `enum` and `pattern`, which the two inputs use;
   - decisions 9 and 10 in its "Decisions made beyond the requirements".

## Why this shape

- **Minor additions, not new major versions.** A command, a tool and an optional result field are things a caller that doesn't know them can ignore, as the command line contract already says of its output: "A field this version doesn't know may appear in a later minor version, and a reader ignores it". The tool server's result is read the same way (its decision 3). Nothing an existing caller relies on changes, so `cli/1` and `tool-server/1` keep their names.
- **`change.request` keeps the name M1-04 gave it.** It was listed so clients could see every tool Quorfee would have, and M2-06 is the Feature it named as the one that brings it.
- **Deciding a Change stays on the command line.** Neither way in can yet check that whoever decides holds the gate's responsibility (M2-02, M3-01.T5), and a decision through chat would be a tool call made on someone's behalf. The tool server contract's decision 9 records this.
- **In the same pull request as the code**, so the contracts never describe commands and tools the program doesn't have, and the program never has ones the contracts don't describe.
