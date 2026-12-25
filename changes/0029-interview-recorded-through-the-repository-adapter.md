# Change 0029: The setup interview recorded through the repository adapter

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, for M2-01.T4 (Quorfee/Quorfee#305).
- **Kind:** One contract changed, by optional additions: the command line contract (`cli/1`) gains `--adapters` and `--by` on `interview`, and `interview` now records the profile through the suite's repository adapter. The interview contract (`interview/1`) and the profile contract (`profile/1`) gain a recorded decision and a clarified rule, which change no field. Two Features' specs each gain one acceptance criterion: [M4-03.R1](../backlog/features/M4-03.md#m4-03r1-switching-adapters-is-one-profile-change-with-no-requirement-changes) and [M3-03.R1](../backlog/features/M3-03.md#m3-03r1-workflow-patterns-are-data-selectable-by-profile). No Vision document changes. No Feature, Requirement, Test or Task is added or removed.
- **Requested by:** owner, 21 December 2026, choosing to keep M2-01 open with a fix-up Task after the independent verification of M2-01 ([results on #16](https://github.com/Quorfee/Quorfee/issues/16#issuecomment-7917250214)); under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`), working M2-01.T4
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line; a new or changed acceptance criterion goes through the backlog's gate, [ISSUES.md](../ISSUES.md))
- **Builds on:** [Change 0017](0017-setup-interview-profile-and-interview-command.md), [Change 0022](0022-repository-adapters-beside-quorfee.md) and [Change 0026](0026-move-suite-and-informers-from-check.md)

> This record's format is provisional, as Change 0018's is.

## What was raised

The independent Tester found:

1. With the suite made through a repository adapter, `quorfee interview` said no adapter for the repository was installed, and that installing one would help, when one was installed and bound.
2. In a suite with a repository adapter, `quorfee interview` left `profile.md` as an uncommitted change, outside the suite's history.
3. When no adapter of a capability was installed at all, the notice for a question that must be compatible with earlier answers named those answers as the reason.
4. Nothing said who would feed the installed adapters into the interview, though repository adapters were already installable (M2-07).

## What changes

1. **[The command line contract](../contracts/cli/README.md)** (`cli/1`):
   - `interview` takes `--adapters` and `--by`, as `init` does.
   - When the profile binds a repository adapter, `interview` doesn't ask where the apps are kept, and says that the binding stands and that choosing another is a Change that moves the whole history.
   - Once written, `profile.md` is recorded through the bound adapter as one change by `--by`. `interview` is refused, asking nothing, when the bound adapter isn't installed, and puts `profile.md` back (exit 3) when the adapter can't record it.
   - The repository adapters installed are offered for where the apps are kept. In a suite made as a plain folder, choosing one provisions the suite repository through it, as `init` would have.
   - Recorded decision 30.
2. **[The interview contract](../contracts/interview/README.md)**: decision 11 records who offers installed adapters and workflow patterns to the interview, and when. Decision 10 gains a sentence pointing to it.
3. **[The profile contract](../contracts/profile/README.md)**, rule 5: the interview doesn't ask the questions for capabilities already bound.
4. **Specs:** M4-03.R1 gains the criterion that the setup interview offers each capability's installed adapters, from their manifests (M4-03.T2, Quorfee/Quorfee#152, implements it). M3-03.R1 gains the criterion that it offers the installed workflow patterns (M3-03.T2, Quorfee/Quorfee#127).
5. **Fix with no contract change:** the notice for a question with nothing to offer says that none is installed, or, when some are installed but none works with an earlier answer, says that.

## Why this shape

- **A bound capability isn't asked**, rather than asked and overruled, because choosing another adapter for it is a Change, and asking a question whose answer can't stand would mislead.
- **Installed repository adapters are wired in now**, rather than waiting for M4-03, because they are installable today. Choosing one in a plain-folder suite provisions it, because binding an adapter that holds none of the suite's history would leave the profile and the history disagreeing.
- **Refused rather than written unrecorded** when the bound adapter isn't installed, as a Change step is ([cli/1](../contracts/cli/README.md), decision 26).
