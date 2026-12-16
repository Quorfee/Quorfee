# Change 0013: Outside contributions are welcome, and the lawyer's review moves to before version 1.0

- **Status:** Proposed. Decided by the owner on 16 December 2026, in conversation, answering informers 1 and 2 of [Change 0012](0012-quorfee-is-public.md). Approved and applied when the owner approves the pull request that adds it.
- **Kind:** One paragraph of [CONTRIBUTING.md](../CONTRIBUTING.md) replaced, an amendment note added to an accepted decision ([ADR 0012](../decisions/0012-licensing-and-embedding.md)), and one recommendation reworded in each of [CLA.md](../CLA.md), [TRADEMARKS.md](../TRADEMARKS.md) and [docs/PRIVACY.md](../docs/PRIVACY.md). No Vision document changes, and no Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, in conversation, 16 December 2026
- **Drafted by:** an AI agent session, acting for the project-manager role (`plan-work`)
- **Gate:** owner (decision records and contribution terms only with the owner's approval, [CONTRIBUTING.md](../CONTRIBUTING.md))
- **Builds on:** [Change 0012](0012-quorfee-is-public.md), [ADR 0012](../decisions/0012-licensing-and-embedding.md)

> This record's format is provisional. Quorfee's own records move to `change/1` ([contracts/change](../contracts/change/README.md)) through a Change once M2-06's check lands.

## The owner's decisions

1. **Outside contributions are accepted** (Change 0012, informer 1, option A), on the terms already written:
   - a pull request from the template, with the Contributor Licence Agreement's box ticked;
   - checked by CI and reviewed by the roles;
   - merged only with the owner's approval where the gate asks for it.
2. **The lawyer's review is recommended before version 1.0**, not before going public (Change 0012, informer 2, option A). This is an informed choice: the repository went public, and now accepts outside contributions, without the review. The review is postponed, not dropped. Until version 1.0 the README's notice covers the gap: Quorfee is alpha, and its licences may change.

## What changes

1. **[CONTRIBUTING.md](../CONTRIBUTING.md)**, "Licence and contribution terms": "Until the repository is made public, contributions come from the owner and the agent sessions working for them" becomes a paragraph welcoming outside contributions on those terms. It points to "Doing a Task" and to the README's alpha notice.
2. **[ADR 0012](../decisions/0012-licensing-and-embedding.md)** keeps its text, as an accepted decision does. It gains an amendment note under its legal-advice notice, the way [ADR 0009](../decisions/0009-suite-and-app-repository-layouts.md) records [Change 0007](0007-retired-roles-and-responsibilities.md).
3. **[CLA.md](../CLA.md), [TRADEMARKS.md](../TRADEMARKS.md) and [docs/PRIVACY.md](../docs/PRIVACY.md)**: each recommends the review "before version 1.0" instead of before going public or before outside contributions, linking here.

## Left as it is

- **[backlog/features/M0-04.md](../backlog/features/M0-04.md)** asks the ADR's author to "recommend a review by an open source lawyer before public release". It's an instruction for writing ADR 0012, already done, and "public release" reads as a release, which version 1.0 will be. Not reworded.
- **The lawyer's questions** in ADR 0012 still stand, for that review.

## Informers for the owner

1. **A private way to report vulnerabilities.** CONTRIBUTING.md's Security section tells people to "tell the owner privately", and now outside contributors read it too. There's no private channel yet. *Recommended:* switch on private vulnerability reporting in the repository's settings (free for public repositories, Change 0012 informer 3), then name it in the Security section in a later Change.
2. **CLA acceptance is a ticked box.** An outside contributor accepts the CLA by ticking its box in the pull request template (CONTRIBUTING.md). That is what the owner chose in ADR 0012. A bot that records signatures is a later option, and its legal weight is one of the questions for the review.
