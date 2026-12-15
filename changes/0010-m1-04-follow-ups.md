# Change 0010: M1-04's follow-ups: the tool server's local files in the privacy statement, and the builder verifying M1-04

- **Status:** Proposed. Requested by the owner on 15 December 2026, in conversation. Approved and applied when the owner approves the pull request that adds it.
- **Kind:** One row added to [docs/PRIVACY.md](../docs/PRIVACY.md), and one entry added to the register of exceptions, [SELF_APPLIED.md](../SELF_APPLIED.md). No Vision document changes, and no Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, in conversation, 15 December 2026, answering the informers on Quorfee/Quorfee#250
- **Drafted by:** an AI agent session, acting for the privacy and compliance officer role (`assess-privacy`) and the project-manager role (`plan-work`)
- **Gate:** owner (register entries only with the owner's approval, [SELF_APPLIED.md](../SELF_APPLIED.md); the privacy statement needed owner approval when it was added, M0-04.T4)
- **Builds on:** M1-04.T1 (Quorfee/Quorfee#101, pull request Quorfee/Quorfee#250)

> This record's format is provisional. The Change format is settled by M2-06.

## What was raised

Quorfee/Quorfee#250 added Quorfee's tool server and raised three informers. The owner answered all three on 15 December 2026, and gave an informed choice on verification:

1. **M1-04 closes once its two Tests pass**, though three of its six tools still answer `not-available`. Each later Feature switches its tool on. Nothing to change in a document: this is recorded here and on Quorfee/Quorfee#14.
2. **Registering `quorfee serve` with chat clients is a follow-up Task under M1-03.** Opened as its own issue: nothing to change here.
3. **The privacy statement names the tool server's two local files.** [docs/PRIVACY.md](../docs/PRIVACY.md) says Quorfee stores nothing of the owner's anywhere they didn't choose, but `quorfee serve` keeps `callers.json` and `access.log` in Quorfee's own folder for the account.
4. **The agent session that built M1-04.T1 may verify M1-04's Tests**, as an informed choice. [AGENTS.md](../AGENTS.md) and [ISSUES.md](../ISSUES.md) allow this only where the profile records it, and for Quorfee's own suite the register of exceptions is that record.

## What changes

1. **[docs/PRIVACY.md](../docs/PRIVACY.md)**, section 1 (**You control storage**), gains a row for the tool server's callers and access log: where they are kept, who can read them, what each holds and what neither ever holds.
2. **[SELF_APPLIED.md](../SELF_APPLIED.md)** gains entry **E6**: the session that built M1-04.T1 also verifies M1-04.V1 and M1-04.V2.

## Why this shape

- **A row in the storage table, not a new section.** The two files are something Quorfee stores, so they belong with the other answers to "where is it kept". The text follows the [tool server contract](../contracts/tool-server/README.md), so the two documents say the same thing.
- **E6 is as narrow as the owner's choice.** It covers two named Tests. Separation of duties stays the rule everywhere else, and another exception needs another entry.
- **Why the exception is contained.** M1-04.V1 and M1-04.V2 are black-box conformance tests, written against the published contract and run by CI on all six targets. So the builder verifying them is a smaller risk than for a review or a demonstration.

## Informers for the owner

None. If you'd prefer E6 to cover more, such as every Test of a Feature whose Tests are all automated, change it in this pull request before approving.
