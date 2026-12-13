# Change 0004: A lightweight backlog: only Features and Tasks are issues

- **Status:** Proposed. Drafted at the owner's request; awaiting the owner's approval of this branch before anything is loaded into GitHub.
- **Kind:** Suite-level change to Quorfee's own suite (backlog structure only). No Vision document or idea document changes. No Feature, Requirement, Task or Test is added, removed or reworded.
- **Requested by:** owner, in conversation, 13 December 2026
- **Drafted by:** an AI agent session, acting for the project-manager role (planning)
- **Gate:** owner (Quorfee's own profile: backlog changes need owner approval)
- **Builds on:** [Change 0003](0003-phased-delivery.md) (phased delivery)

> This record's format is provisional. The Change format is settled by M2-06.

## What

1. **Only Features and Tasks are GitHub issues.** 74 Features and 123 Tasks: 197 issues, down from 504.
2. **Requirements and Tests move into the repository**, one spec file per Feature: [`backlog/features/<ID>.md`](../backlog/features/). Each Requirement is a `###` section; its Tests are bullets under it. A Test that verifies several Requirements is written under the first and referenced from the others.
3. **Iterations stay as milestones**, set on Feature and Task issues.
4. **Custom issue fields and issue types are dropped.** Their values become plain text in the spec files and issue bodies, with the same allowed values. `feature`, `task` and `role:<id>` labels do the slicing.
5. **`ISSUES.md` keeps the conventions** for agents and describes the new structure. The backlog moves to [`backlog/`](../backlog/README.md).
6. **A loader that respects GitHub's limits** ([`scripts/backlog/load_github.py`](../scripts/backlog/load_github.py)): dry run by default; writes kept below GitHub's secondary limits (1 s apart, at most 60 a minute and 400 an hour); waits as long as GitHub asks when throttled; resumable from saved progress instead of rolled back; reuses existing issues by ID and never creates one twice, even after a timeout; makes no Projects API calls (the Project's auto-add workflow picks the issues up). Tested against a fake GitHub ([`test_load_github.py`](../scripts/backlog/test_load_github.py)).
7. **Tasks can be loaded an iteration at a time** (`--iterations 0-2`), so the Project holds the work in hand, not the whole plan.

IDs don't change. Nothing in the content of the backlog changes: [`scripts/backlog/split_issues.py`](../scripts/backlog/split_issues.py) moved it mechanically, and every line of every item was checked to be present in the new files.

## Why

- Loading 504 issues with custom types, fields and nested sub-issues into a GitHub Project took about two hours, hit API throttling repeatedly, and left a Project too large to use.
- Requirements and Tests don't move through a board: they are specification. As issues they tripled the item count and had to be kept in step with the documents they came from.
- With each fact in one place (spec in the repository, work and status in GitHub), nothing needs syncing.

## Consequences

- A Requirement's progress bar (passing Tests as closed sub-issues) is gone. A Test's result is recorded in the pull request that closes the Task, and a Feature's progress is its Tasks' progress.
- Changing a Requirement or Test is a pull request to its spec file, through the same owner gate as any backlog change.
- `backlog/TASKS.md` exists only until the load is done, then it is deleted so GitHub is the only copy of the Tasks.

## Informers for the owner

1. **Old issues.** If the 504 issues from the earlier load still exist, the loader can reuse their Features and Tasks and close the Requirement and Test issues as *not planned*, each with a link to its spec file (`--close-superseded`). *Recommended:* do that, rather than deleting them, so history and links are kept. Alternatively, delete the old issues and Project in GitHub first and load fresh.
2. **How much to load.** *Recommended:* load all 74 Features, and the Tasks of Iterations 0 to 2 (40 Tasks), and load later iterations' Tasks when they are planned. Alternatively, load all 123 Tasks now (384 writes, about 6 minutes).
3. **Feature dependencies.** *Recommended:* keep "Depends on" as links in the Feature issue body (no extra calls). Alternatively, `--dependencies` also records them as GitHub blocked-by links, about 100 more calls.
