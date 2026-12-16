# Change 0012: Quorfee is public

- **Status:** Proposed. Requested by the owner on 16 December 2026, in conversation. Approved and applied when the owner approves the pull request that adds it.
- **Kind:** A milestone recorded, and the facts that changed with it brought up to date: a few words in an idea document ([README.md](../README.md)), and the CI documentation and one comment ([.github/workflows/README.md](../.github/workflows/README.md), [ci.yml](../.github/workflows/ci.yml)). No Vision document changes. No workflow behaves differently, and no Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, in conversation, 16 December 2026
- **Drafted by:** an AI agent session, acting for the project-manager role (`plan-work`) and the release engineer role (`maintain-pipeline`)
- **Gate:** owner (idea documents only with the owner's approval, [CONTRIBUTING.md](../CONTRIBUTING.md))
- **Builds on:** [Change 0011](0011-readme-alpha-notice.md), [LICENSING_INTENT.md](../LICENSING_INTENT.md) point 1, [ADR 0012](../decisions/0012-licensing-and-embedding.md)

> This record's format is provisional. Its format, `change/1`, is now a contract ([contracts/change](../contracts/change/README.md)); Quorfee's own records move to it through a Change once M2-06's check lands.

## The milestone

**The owner made Quorfee's repository public on 16 December 2026.** It's a line in the sand from the Vision: [LICENSING_INTENT.md](../LICENSING_INTENT.md) point 1 says "Once it has reached basic maturity it will be made public." The owner judged that the time had come, at version 0 and alpha, on the condition set in [Change 0011](0011-readme-alpha-notice.md): the README says at the top that Quorfee is a work in progress, and that everything, licences included, may change before version 1.0.

Before the switch, an agent session scanned every commit, branch and pull request ref with gitleaks (the version CI pins). It found no secret, and no sensitive file was ever committed. Two early commits carry the owner's personal email address in their metadata. The owner was told and chose to go public.

## What changed with it

- **GitHub Actions run free.** Private repositories on a personal account use a monthly allowance of minutes, which ran out on 16 December 2026 and stopped every job from starting. Standard GitHub-hosted runners are free for public repositories, Mac and Windows included. Every workflow runs on pull requests and pushes as it did before the cap.
- **CodeQL runs.** `ci.yml` has always run it only on a public repository, because it is free there, and its terms allow it on private code only with GitHub Code Security ([.github/workflows/README.md](../.github/workflows/README.md), decision 1). It now runs on every change, with no change to the workflow.
- **The board workflow's token needs less.** `PROJECT_TOKEN` needed the `repo` scope only to read a private repository.

## What changes

1. **[README.md](../README.md):** the alpha notice says "public since 16 December 2026".
2. **[.github/workflows/README.md](../.github/workflows/README.md):**
   - the CodeQL row says it runs now;
   - decisions 1 and 11 each gain a sentence saying the repository is public (each decision itself is unchanged);
   - the `PROJECT_TOKEN` row says `repo` can be dropped.
3. **[ci.yml](../.github/workflows/ci.yml):** the comment on the CodeQL job says it runs now. Its condition is unchanged, so a private fork still skips it.

## Informers for the owner

1. **Outside contributions.** [CONTRIBUTING.md](../CONTRIBUTING.md) says "Until the repository is made public, contributions come from the owner and the agent sessions working for them", and says nothing about what happens after. Anyone can now open a pull request. *Options:*
   - A (recommended): accept outside pull requests on the terms already written: the CLA box, the template, and review by the roles. The line is then reworded in a Change.
   - B: say plainly that outside contributions aren't accepted until a later milestone, such as 1.0. Forks are still free.
   - C: leave it until someone asks.

   This record changes nothing in CONTRIBUTING.md until you choose.
2. **The lawyer's review.** [ADR 0012](../decisions/0012-licensing-and-embedding.md), [TRADEMARKS.md](../TRADEMARKS.md) and [docs/PRIVACY.md](../docs/PRIVACY.md) each recommend a review by a lawyer "before the repository is made public". The repository is public without one. *Options:*
   - A (recommended): record it as an informed choice. Alpha is covered by the README's notice that licences may change, and the review happens before version 1.0. The three recommendations would then read "before version 1.0", in a Change.
   - B: get the review now.

   This record doesn't reword them until you choose.
3. **GitHub's free features for public repositories**, which only the owner can switch on in the repository's settings:
   - secret scanning with push protection, which refuses a push holding a known kind of secret;
   - Dependabot alerts;
   - private vulnerability reporting, which gives people a private way to report a security problem.

   None of them replaces the free tools CI already runs, and none costs anything. The repository has no `SECURITY.md` yet, so turning on private vulnerability reporting is the quickest way to give reporters a channel.
4. **Reduce `PROJECT_TOKEN`** to the `project` scope, by making a new classic token and replacing the secret. A token that can do less is safer if it leaks.
