# Change 0032: A purge finds every form quorfee writes, reads proposals, and names what it can't read

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, for M2-09.T5 (Quorfee/Quorfee#312).
- **Kind:** One contract changed, in what an existing command does: the command line contract (`cli/1`). `purge` finds more forms of a text and reads proposals; it gains one refusal, `purge-path-taken`; and two refusals' messages say more. No schema changes. No Vision document changes. No Feature, Requirement, Test or Task is added, removed or reworded. [docs/PURGE.md](../docs/PURGE.md), Quorfee's own procedure, is corrected in the same pull request; it needs the owner's approval too (M2-09.T4's rule).
- **Requested by:** owner, 26 December 2026, choosing to fix the gaps the independent testing of M2-09 found as a Task of M2-09 (Quorfee/Quorfee#282); under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`), working M2-09.T5
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** [Change 0027](0027-purge-in-the-repository-change-and-decision-log-contracts.md), [Change 0028](0028-purge-command-in-the-cli.md) and [ADR 0013](../decisions/0013-purging-recorded-history.md)

> This record's format is provisional, as Change 0018's is.

## What was raised

The independent testing of M2-09 (Quorfee/Quorfee#282, 26 December 2026) found a purge leaving what it should have removed, or refusing for a reason that wasn't the real one:

- a text in a Change's title, since the record's file name holds the title in hyphens;
- a text with a double quote, which a record holds escaped, leaving the log unable to verify on Git and the text in place on a plain folder;
- a text only on another branch or in a proposal, reported as nowhere;
- a rename onto a file already there, which replaced it;
- a person's name in the decision log, refused with a message about record paths.

## What changes

1. **[The command line contract](../contracts/cli/README.md)** (`cli/1`), `purge`:
   - The text is also matched as a record or other structured file escapes it, and, in a path, in any case with anything but a letter or digit between its words, as a record's file name holds its title, cut short where the name is.
   - `--propose` also looks in every proposal the repository keeps, open or closed.
   - `purge-not-found` names what quorfee couldn't read, and says a version control system's other branches and tags are beyond it.
   - `purge-in-log` says where in the log the text is: a name of who took a step, or a record's path a `decision-log/1` line keeps.
   - New: `purge-path-taken`, when the purge would rename a file onto a path already there, from `--propose` and `--apply`.
   - Recorded decision 36.

## Why this shape

- **The core finds forms; adapters match exactly** (repository capability, purging rule 2). So the escaped and hyphenated forms are found by the core and given to the adapter, and every adapter rewrites history the same way.
- **A name in the decision log stays refused.** The log is never rewritten (decision contract, rule 11), and it names who took each step. Purging the name everywhere else would leave it in the log beside a record saying it was purged. So the refusal says what to do instead: purge what was written about the person, without the name. Changing that needs a decision about the log, which this Change doesn't make.
- **A rename onto a path already there is refused, not chosen for the owner.** Either file could be the one to keep, and the one already there doesn't hold the text.
- **What quorfee can't read is named, not guessed at.** The repository capability has no operation that reads another branch, so quorfee can't search one; it says so, and the Git adapter names in `unreached` any copy it finds written another way.
