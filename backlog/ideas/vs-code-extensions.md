# Visual Studio Code extensions for setting up, defining and changing

- **Raised:** 18 December 2026, by the owner, in conversation

Wrap Quorfee's everyday path in Visual Studio Code extensions, so it is extra easy to use for people who would rather not work through an AI chat or the command line. The owner described three scopes:

1. **Setting up a suite.** The whole process from the initial pull of Quorfee to the suite's definition: the set up a suite phase in [ISSUES.md](../../ISSUES.md), ending where the suite is reported as set up ([M4-08](../features/M4-08.md)).
2. **Defining an app.** The individual app creation phase, ending where an app is reported as ready to build (also M4-08).
3. **Migrations and changes.** Help with migrating a suite's and an app's settings, and with changing them later: for example moving an app to a newer pinned copy of the suite's files ([The Suite Repository](../../SUITE_REPOSITORY.md)), or raising a Change to an earlier phase's output.

The extensions would sit on the same contracts, CLI and packs the chat and command-line paths use, rather than being a separate way in, so all three paths stay in step. An extension distributed ahead of time was also one of the options raised when GitHub Copilot couldn't find the pack in M1-03.V1 ([review](../../decisions/REVIEW-M1-03-V1-github-copilot.md)).

## How to package them

**The owner's preferred approach (18 December 2026): an extension pack.** One pack that a person installs as one, which groups smaller extensions underneath (per phase, per duty, or both). It is easy for a newcomer, who installs the pack and gets the whole path, and flexible for someone who only needs one part, who installs just that extension, without growing into a monster, monolithic extension. How to split the extensions inside the pack is for when the idea is firmed into the plan.

The options weighed, between ease of use and flexibility on one side and a monster, monolithic extension on the other:

- **One extension.** Simplest to find, install and keep up to date, with one consistent experience across the whole path. But it grows into a monolith: large, slower to load, harder to test and release, and people carry parts they never use (most people set up a suite once but define and change apps often).
- **One extension per phase** (set up a suite, define an app, change). Follows the phases Quorfee already has, so each is smaller and can be released on its own, and someone who only defines apps installs only that. But a person going end to end installs several, and anything shared between phases (reading the profile, running the CLI, showing informers) has to live somewhere, perhaps in a small shared base extension or an extension pack that installs them together.
- **One extension per duty** (for example requirements, gates and approvals, adapters, migrations), closer to Quorfee's roles and responsibilities. The most flexible, and it could match what each role actually does. But it means the most extensions to find and keep in step, and it could fragment the experience along lines a newcomer doesn't yet understand.
- **An extension pack grouping smaller extensions** (the chosen approach above). Gets the ease of the single extension and the flexibility of the split ones. Its cost is the shared base the smaller extensions need, and keeping their versions in step within the pack.
