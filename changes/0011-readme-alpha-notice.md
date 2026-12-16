# Change 0011: The README says Quorfee is a work in progress, version 0 and alpha, with licences that may change before 1.0

- **Status:** Proposed. Requested by the owner on 16 December 2026, in conversation. Approved and applied when the owner approves the pull request that adds it.
- **Kind:** A notice added at the top of an idea document ([README.md](../README.md)). No Vision document changes, and no Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, in conversation, 16 December 2026, on deciding to make the repository public
- **Drafted by:** an AI agent session, acting for the project-manager role (`plan-work`)
- **Gate:** owner (idea documents only with the owner's approval, [CONTRIBUTING.md](../CONTRIBUTING.md))
- **Builds on:** [ADR 0012](../decisions/0012-licensing-and-embedding.md), [CLA.md](../CLA.md), [Change 0009](0009-readme-funding-statement.md)

> This record's format is provisional. The Change format is settled by M2-06 (Quorfee/Quorfee#105, pull request Quorfee/Quorfee#255).

## What was raised

GitHub Actions minutes for private repositories on a personal account ran out on 16 December 2026, and jobs stopped starting. Standard runners are free for public repositories, so the owner decided to make the repository public. Before that, the owner asked that the README make clear, at the top, that Quorfee is a work in progress at version 0 and alpha, and that everything, licensing included, may change until version 1.0.

## What changes

[README.md](../README.md) gains a notice straight after its title:

> **Work in progress: version 0, alpha.** Quorfee is being built in the open and isn't ready to use yet. There is no release: the version is 0.0.0-dev, and every 0.x version is alpha. Until version 1.0, anything may change without notice, including the commands, the file formats and contracts, these documents and the licences.
>
> **Licensing may change before 1.0.** The intent behind Quorfee's licensing is settled ([Licensing Intent](../LICENSING_INTENT.md)). The licences that deliver it ([ADR 0012](../decisions/0012-licensing-and-embedding.md), `LICENSES/` and `REUSE.toml`) may still change before version 1.0. Every released version stays available under the licence it was released under ([Contributor Licence Agreement](../CLA.md), point 7). Nothing here is legal advice.

It uses GitHub's "Important" box, so it stands out above the Concept.

## Why this shape

- **The intent is settled; the licences aren't fixed.** [LICENSING_INTENT.md](../LICENSING_INTENT.md) is part of the Vision and changes only through the owner's Change, so the notice doesn't say it may change. What may change before 1.0 is how the intent is delivered: the licences ADR 0012 chose and where each applies.
- **"Each version keeps its licence" is a promise Quorfee already makes.** [CLA.md](../CLA.md) point 7 promises that every released version stays available under the licence it was released under. The notice repeats it, so someone using a released version knows a later change of licence doesn't take back the one they have.
- **"Version 0" matches the code.** The CLI reports `0.0.0-dev` (`core/src/Quorfee.Cli/Quorfee.Cli.csproj`), and there are no releases or tags.
- **"No legal advice"** follows LICENSING_INTENT.md's own note that it "is not itself a licence or legal advice".

## Informers for the owner

1. **Going public before "basic maturity".** [LICENSING_INTENT.md](../LICENSING_INTENT.md) point 1 says: "Once it has reached basic maturity it will be made public." Making the repository public now, at alpha, is a judgement only the owner can make, and the owner made it on 16 December 2026, with this notice as the condition. This record keeps that judgement. If you'd rather read point 1 as forbidding it until later, the alternative is to stay private and cut the Actions cost by changing the workflows instead (fewer Mac and Windows builds).
2. **Making the repository public is done by the owner, in the repository's settings**, after this pull request merges. Publishing exposes the whole history, so check it first: no secret, credential or live data has ever been committed (AGENTS.md). CI's secret scan covers current changes. A scan of the full history before the switch is recommended, and an agent session can run it on request.
3. **Wording.** If you'd prefer different wording, change it in this pull request before approving.
