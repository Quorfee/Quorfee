# Change 0031: Profile version 2 in the core, and gate holders checked

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, for M2-02.T2 (Quorfee/Quorfee#111).
- **Kind:** Two contracts changed, by additions that change no field: the command line contract (`cli/1`) and the profile contract (`profile/2`). No Vision document changes. No Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, 21 December 2026, asking for M2-02 to start ("Both"); and 18 December 2026, deciding that the gate-holder check waits for M2-02, with no stopgap (recorded on Quorfee/Quorfee#19); under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`), working M2-02.T2
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** [Change 0030](0030-profile-2-owner-types-and-migrations.md), which added `profile/2`; [Change 0029](0029-interview-recorded-through-the-repository-adapter.md); [Change 0028](0028-purge-command-in-the-cli.md)

> This record's format is provisional, as Change 0018's is.

## What changes

1. **[The command line contract](../contracts/cli/README.md)** (`cli/1`):
   - The setup interview, in `init` and `interview`, writes `profile/2`, naming whoever answers (`--by`) as the profile's `owner`. `init`'s bindings-only profile is `profile/2` too. Recorded decision 35.
   - `check` checks a suite's `profile.md` against the profile contract, with each finding a `profile-not-valid` problem in plain words, and a notice for a profile still on `profile/1`.
   - `change --approve`/`--reject` and `decision --accept`/`--reject` are refused (`not-gate-holder`) when whoever takes the step doesn't hold the gate's responsibility, as the profile says. When the profile can't say, because it isn't set up or names no owner, the step goes ahead with a notice. This replaces the notice that the check waited for M2-02.
   - A standalone app's own record of a suite purge is approved by the suite's gate holder, whose approval stands for the app's gate (decision 34), so it isn't checked against the app's gate.
2. **[The profile contract](../contracts/profile/README.md)**: decisions 9 and 10. The core reads and checks both versions and writes only `profile/2`; it writes one canonical form, and its plain-English diff compares fields, not text.

## Why this shape

- **The owner is whoever answers**, rather than a new question in every flow, because whoever runs the setup interview is setting up their own suite, and `--by` already names them as the change's author. It is changed later like any other answer.
- **A `profile/1` profile still works**, with a notice, rather than being refused or migrated without asking, because migrating changes `profile.md`, which is a Change (profile contract, rule 10), and the owner decides when.
- **A decision goes ahead when the profile can't say who holds the gate**, with a notice, because refusing would lock a suite that isn't set up out of its own Change process; once the profile names an owner, the check holds.

## What isn't in this Change

The profile change flow (proposing a new profile, or a migration, as a Change, and applying it once approved), the tool server's `profile.set`, and marking apps for regeneration when an adapter changes come in the next pull request for M2-02.T2, through a Change of their own.
