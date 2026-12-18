# Change 0016: The setup interview writes a provisional profile, and gains its own command

- **Status:** Proposed, with the pull request for M2-01.T2 (Quorfee/Quorfee#104). Approved when the owner approves that pull request.
- **Kind:** One contract added, provisional: the profile (`profile/1`). Two contracts extended, each by a minor addition that existing callers can ignore: the interview flow contract (`interview/1`) and the command line contract (`cli/1`). The status notice of the command line and tool server contracts' worked examples changes wording. No Vision document changes, and no Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, 18 December 2026, choosing on a decision card in the project thread that the setup interview should "write profile.md now", with provisional front matter that M2-02 then fits around, rather than save to a separate answers file or not save at all.
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`), working M2-01.T2
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** M2-01.T1 (Quorfee/Quorfee#103, the interview flow contract), M2-01.T3 (Quorfee/Quorfee#234, M2-01.R4), M1-02 (the command line contract and the profile hook), [Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md) (the owner's rule that a contract change always has a Change record)

> This record's format is provisional. Quorfee's own records move to the `change/1` format of [contracts/change](../contracts/change/README.md) through a later Change, which this one doesn't attempt.

## What was raised

M2-01.T2 builds the setup interview and wires it to `quorfee init`. The interview's answers must be kept somewhere, but the profile's own Feature, M2-02, depends on M2-01, M2-06 and M2-07, so it can't come first. The owner chose to have the interview write `profile.md` now. M2-01.R4 (start with one platform) was added to M2-01.T2 at the owner's agreement on Quorfee/Quorfee#265, and its advice needs a place in the flow's data.

## What changes

1. **[The profile contract](../contracts/profile/README.md)** (`profile/1`, new, provisional, [schema](../contracts/profile/profile.schema.json)): `format`, `interview`, `owner-type`, `adapters` (the capability bindings, the only place technology is recorded), `answers`, `planned` and `ask-later`. M2-02 builds on it.
2. **[The interview flow contract](../contracts/interview/README.md)** (`interview/1`, [schema](../contracts/interview/interview.schema.json)): an optional `advise-one` on a multiple choice, with `adds`, `suggest` and `short-for`, and how a flow is run with it. The default flow, [`setup.json`](../contracts/interview/setup.json), uses it on `form-factors`.
3. **[The command line contract](../contracts/cli/README.md)** (`cli/1`, [schema](../contracts/cli/cli.schema.json)):
   - `init`'s step 4 runs the setup interview when the command may ask, and writes the placeholder otherwise;
   - a new command, `interview`, which runs the setup interview in a suite whose profile isn't set up yet, and `interview` in the `command` field's values;
   - decisions 12 and 13.
4. **The "profile isn't set up" notice** now says how to set it up: "Run quorfee interview in a terminal to answer Quorfee's setup interview, which writes it." The worked examples of the command line and tool server contracts show the new wording.

## Why this shape

- **A provisional `profile/1`, not a separate answers file.** The owner's choice. One home for the answers, which M2-02 builds on, rather than a second file to move them out of later.
- **Minor additions, not new major versions.** `advise-one`, a command and an enum value are things a reader that doesn't know them can ignore.
- **`interview` as its own command.** AI tools run `init` with `--non-interactive` ([ai-tool capability](../contracts/capabilities/ai-tool/README.md), decision 6), so without it a suite made that way could never have its interview answered. The person runs `quorfee interview` in their own terminal. Reaching the person through the AI tool itself comes with `profile.set` (M2-02).
- **The advice is data.** The engine holds no question of its own (M2-01.R1), so which question gets the advice is written in the flow, not the code.
- **In the same pull request as the code**, so the contracts never describe what the program doesn't do, and the reverse.
