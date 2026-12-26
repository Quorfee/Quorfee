# Change 0032: Changes to the profile through a Change, and apps marked for regeneration

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, for M2-02.T2 (Quorfee/Quorfee#111).
- **Kind:** Four contracts changed, by optional additions: the command line contract (`cli/1`) gains `profile` and new result fields; the tool server contract (`tool-server/1`) makes `profile.set` available, with an input and a result field; the app contract (`app/1`) gains the optional `regenerate` field; the profile contract (`profile/2`) gains decision 11. The interview contract's decision 10 gains a sentence. No Vision document changes. No Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, 21 December 2026, asking for M2-02 to start ("Both"); and 18 December 2026, deciding that answering the interview from an AI tool waits for `profile.set` (interview contract, decision 10); under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`), working M2-02.T2
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** [Change 0031](0031-profile-2-in-the-core-and-gate-holders-checked.md), [Change 0030](0030-profile-2-owner-types-and-migrations.md), [Change 0024](0024-suite-updates-offered-to-apps.md)

> This record's format is provisional, as Change 0018's is.

## What changes

1. **[The command line contract](../contracts/cli/README.md)** (`cli/1`):
   - `quorfee profile --propose --file <profile.md>` or `--propose --migrate [--owner <name>]` proposes the whole new profile as a Change titled `Change the suite's profile`, through the gate the current profile names, with what it changes in plain English (`profileChanges`) and the apps it marks (`marked`). With `needs-approval: false` and a proposer who holds the gate, it is approved and applied at once (`applied`).
   - `quorfee profile --apply <id>` writes the approved profile, marks every app inside the suite with `regenerate` when the adapters change, and records them as one change. It refuses a Change proposed against a profile that has changed since.
   - `update --apply` marks a standalone app with `regenerate` when the version it takes binds other adapters.
   - Recorded decisions 36 to 38.
2. **[The tool server contract](../contracts/tool-server/README.md)** (`tool-server/1`): `profile.set` takes `profile`, the whole profile, and `why`. It sets up a profile that isn't set up yet, as the interview would, or proposes a change to one that is, and returns `profileChanges`. It proposes only. Recorded decision 13.
3. **[The app contract](../contracts/app/README.md)** (`app/1`): optional `regenerate`, the id of the Change that last changed the app's adapters since it was last generated. Rule 6 and decision 14.
4. **[The profile contract](../contracts/profile/README.md)**: decision 11, how a change to the profile is made.
5. **[The interview contract](../contracts/interview/README.md)**, decision 10: answering the interview from an AI tool now goes through `profile.set`.

## Why this shape

- **The whole profile is proposed, and kept in the Change's body**, so the approver reads exactly what will be written, and nothing outside the log holds a proposal. Applying checks the profile it was proposed against, by its hash, so a late approval can't undo a change made in between.
- **A separate apply step**, as `update` and `move-suite` have, because approving a Change records its files as they then are, and the profile mustn't change before it is approved.
- **Apps are marked, not regenerated.** Regenerating comes with app generation (Iterations 5 and 6). The mark records which Change made it needed, and the requirements are never touched, which M2-02.V2 checks.
- **`profile.set` proposes only**, even when the profile needs no approval, because deciding through chat waits for the hook's checks (tool server contract, decision 9).

## Owner questions

- **`regenerate` is removed by whatever regenerates the app.** Nothing removes it yet: app generation (M5, M6) does. If you'd rather a command cleared it by hand in the meantime, that would be a new Task.
