# Change 0009: The README says financial contributions are encouraged, never required

- **Status:** Proposed. Requested by the owner on 15 December 2026, in conversation. Approved and applied when the owner approves the pull request that adds it.
- **Kind:** One line added to an idea document ([README.md](../README.md)), and one Test in a backlog spec reworded. No Vision document changes, and no Feature, Requirement or Task is added, removed or reworded.
- **Requested by:** owner, in conversation, 15 December 2026
- **Drafted by:** an AI agent session, acting for the project-manager role (`plan-work`)
- **Gate:** owner (idea documents and the backlog change only with the owner's approval, [CONTRIBUTING.md](../CONTRIBUTING.md))
- **Builds on:** [ADR 0012](../decisions/0012-licensing-and-embedding.md), M0-04.T2 (Quorfee/Quorfee#93, pull request Quorfee/Quorfee#229)

> This record's format is provisional. The Change format is settled by M2-06.

## What was raised

M0-04.R4 asks that financial contributions are covered by "a funding file and a README statement saying they're encouraged and never required" ([LICENSING_INTENT.md](../LICENSING_INTENT.md), point 2). M0-04.T2 added the funding file, [`.github/FUNDING.yml`](../.github/FUNDING.yml), but left out the README statement: `README.md` is an idea document, which agents may propose changes to but never edit on their own. Quorfee/Quorfee#229 proposed the text for the owner. Until it's added, M0-04.R4 isn't met and Feature M0-04 can't close.

Separately, Test M0-04.V1 still asks the owner to confirm "the licence pull request is unmerged". That held while ADR 0012 was proposed. Once the owner accepted it (Quorfee/Quorfee#226), the licence files were rightly merged (Quorfee/Quorfee#227), so as written the Test can't pass.

## What changes

1. **[README.md](../README.md)** gains one line at the end, the text Quorfee/Quorfee#229 proposed, linking the funding file:
   > Financial contributions to Quorfee's creator and its community are encouraged, and never a condition of using Quorfee. Use the Sponsor button, which `.github/FUNDING.yml` sets up.
2. **M0-04.V1** in [backlog/features/M0-04.md](../backlog/features/M0-04.md): "the licence pull request is unmerged" becomes "the licence files for the chosen option are in place and match the accepted ADR". The rest of the Test, and the Requirements it verifies, are unchanged.

## Why this shape

- **The wording is the licensing intent's own.** "Encouraged, and never a condition" follows point 2 of [LICENSING_INTENT.md](../LICENSING_INTENT.md) and the comment already in `.github/FUNDING.yml`, so the README, the funding file and the intent say the same thing.
- **At the end of the README, not in the Concept.** The Concept section describes the framework. Funding is about the project, so it sits after the links, where a reader finishing the page finds it.
- **The Test keeps its purpose.** "Unmerged" protected the order of work: no licence before the decision. The decision is now made, so the Test checks what that order was meant to deliver: the licence files match what the owner chose.

## Informers for the owner

None. If you'd prefer different wording for the README line, change it in this pull request before approving.
