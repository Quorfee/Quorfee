# Catch confidential text before it is recorded

- **Raised:** 20 December 2026, by an AI session acting for the security-officer role, while drafting [M2-09](../features/M2-09.md) (purge information revealed by accident) in [Quorfee/Quorfee#278](https://github.com/Quorfee/Quorfee/pull/278)

Purging (M2-09) cleans up after something has been revealed, but by then people may already have read it, and copies may be beyond reach. It would be better to catch it before it is written down.

M2-07.R5 already refuses credentials and the owner's live data in a repository. Neither check catches confidential prose, such as a requirement that mentions unannounced job cuts, someone's health, or a deal that isn't public yet.

One way: the profile lets the owner name subjects, terms or people that are confidential, and every role, human or AI, gets a warning before a Change, requirement, backlog item or discussion containing one is recorded. An AI role could also flag text that reads as confidential even when no term matches. The warning would be an informer, not a block, so nobody is stopped from writing what they need to.
