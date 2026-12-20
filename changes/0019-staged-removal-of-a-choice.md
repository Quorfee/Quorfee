# Change 0019: Staged removal of a choice, and existing data when a kind changes

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, the one for M4-01.T4 (Quorfee/Quorfee#277).
- **Kind:** One contract changed, as a minor version: the requirements language goes from 1.0 to 1.1 (`requirements/1`). Nothing in 1.0 changes meaning; two things are added. No Vision document changes. No Feature, Requirement or Test is added, removed or reworded. One Task is added: M4-01.T4 (Quorfee/Quorfee#277).
- **Requested by:** owner, 20 December 2026, answering an informer raised by M4-01.T2 (Quorfee/Quorfee#140, pull request #276): "Option one", with the three stages of removal described below in the owner's own words
- **Drafted by:** an AI agent session, acting for the business analyst role (`capture-requirements`), working M4-01.T4
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** [Change 0018](0018-requirements-language-contract.md) (the requirements language contract)

> This record's format is provisional, as Change 0018's is.

## What was raised

In language 1.0 a sentence about existing data can only follow a rule. Some changes can refuse data the app already keeps but aren't changes to a rule, so there was nowhere to say what happens to that data. A one-of losing a choice is one; the contract itself counts it as a tightening. A link to many becoming a link to one is another, and so is any other change to a detail's kind. So the core built in M4-01.T2 refuses all of them (`tightened-without-place`).

The options put to the owner were (a) a Change to the contract, (b) refusing them until one is needed, or (c) not counting them. The owner chose (a), and, for removing a choice, asked for three stages:

> "a logical deactivate, logical full archive and the recorded delete process. The first is a quick fix, clean up later, nothing really breaks and can be reversed easily under review. The second still doesn't completely destroy anything but now makes it absolutely clear you are working with a deprecated stack that needs resolving very soon. The third is the actual tidy up but is recorded fully."

## What changes

1. **[The requirements language contract](../contracts/requirements/README.md)**, to language 1.1 ([schema](../contracts/requirements/requirements.schema.json), [worked example](../contracts/requirements/examples/requirements.md) and [its model](../contracts/requirements/examples/model.json)):
   - **Removing a choice:** a new detail rule, `removed-choice`, for a one-of. It has a sentence for each stage: `C is no longer offered, and ones that have it keep it.` (deactivated), `C is archived, and ones that have it must be changed soon.` (archived) and `C is deleted: during the upgrade, how.` (deleted, with every change recorded). The stages go forward. Before a choice is deleted it is either still removed or offered again, and once deleted it can't go back.
   - **A change to a detail's kind:** any of the three existing-data sentences, written as the first sentence of the Rules cell, read into a new optional `existing-data` on the detail.
2. **[The trace to the sample domains](../samples/requirements-language-trace.md):** one sample requirement for each addition, which M4-07 includes.
3. **The core** reads and checks both, and compares stages from one change to the next (M4-01.T4).

## Why this shape

- **The owner's three stages, as a rule of the detail.** Each stage then has an id, is written in one place (M4-01.R3), and moves forward through Changes like any other rule. Each is a single fixed sentence, as every other detail rule is.
- **Reversible until it's deleted.** Deactivated and archived destroy nothing, so offering the choice again undoes them. Deleted changes data, so it records each change and can't be undone by editing the requirements.
- **A minor version.** Both additions are optional, and a 1.0 document means the same under 1.1, so the major version and the documents' `format: requirements/1` stay as they are.
