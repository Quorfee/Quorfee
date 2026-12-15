# Change 0008: An ideas backlog, outside the plan

- **Status:** Requested by the owner on 15 December 2026, in conversation. The shape below is proposed, and is approved when the owner approves the pull request that adds it.
- **Kind:** Suite-level change to Quorfee's own suite: the backlog gains a place for ideas. No Vision document or idea document changes, and no Feature, Requirement, Task or Test is added, removed or reworded.
- **Requested by:** owner, in conversation, 15 December 2026
- **Drafted by:** an AI agent session, acting for the project-manager role (planning)
- **Gate:** owner (Quorfee's own profile: backlog changes need owner approval)
- **Builds on:** [Change 0004](0004-lightweight-backlog.md) (a lightweight backlog)

> This record's format is provisional. The Change format is settled by M2-06.

## What was asked

The owner is already getting ideas for how Quorfee could grow beyond its current plan, and expects AI sessions to think of more. They asked for a way to capture those ideas, much as they come up in a conversation, on an ideas backlog without iterations, timescales, roles or any commitment to include them. Once the first version is stable, firming those ideas becomes a piece of work in itself, and possibly a feature Quorfee's users would like too.

## What changes

1. **[`backlog/ideas/`](../backlog/ideas/README.md)**: one Markdown file per idea, with a short name, one `Raised` line (when, by whom, where) and free text. There's no iteration, date, role, priority, estimate or status field, and the folder is the list, so there's no index to keep in step. Ideas aren't GitHub issues, so they add nothing to the Project or the milestones.
2. **An idea is never a commitment.** Nothing in the plan may depend on one. The owner may firm one into a Feature through the normal gate, after which the idea says `Became: <Feature ID>`, or set one aside with a reason. Adding or extending an idea is a pull request the owner merges. It needs no Change record.
3. **AI sessions keep ideas out of Task pull requests.** An idea that comes up during a Task is noted in that pull request under "Informers and challenges", marked **Idea** and needing no decision. The owner may ask for it to be written up separately. That keeps to "change what was asked for".
4. **[ISSUES.md](../ISSUES.md) and [backlog/README.md](../backlog/README.md)** each gain a line saying where ideas live.
5. **The first idea** is the owner's own, from the conversation that asked for this: [an ideas pool for every suite, and firming ideas into the plan](../backlog/ideas/ideas-pool-for-suites.md).

## Why this shape

- **Files, not issues.** An issue drags in a milestone, labels and a board, which is the clutter the owner wanted to avoid. Change 0004 kept issues for work only. A file is versioned with the plan it may one day join, and works with any repository host ([ADR 0010](../decisions/0010-repository-capability.md)).
- **In `backlog/`, not at the root.** The root's idea documents ([IDEAS.md](../IDEAS.md) and each idea file) express the owner's settled intent, and agents may only propose changes to them. These ideas are looser, and anyone may raise one. Keeping them apart stops one being mistaken for the other.
- **Minimal fields.** Each field added would be a judgement asked for too early, such as a priority, a size or an owner. An idea gets those when it is firmed into a Feature.

## Informers for the owner

1. **The name.** "Ideas" sits close to the root's idea documents (`IDEAS.md`). *Recommended:* keep "ideas", since it's the owner's own word, with the folder's README saying how the two differ. Alternatives: "proposals", or "someday".
2. **Ideas from AI sessions.** *Recommended:* as in point 3 above: noted in the pull request, and written up only when the owner asks, so ideas never slip into a Task's change. Alternatively, a session could add an idea file in a separate pull request of its own whenever it thinks of one. That catches more, at the cost of more pull requests to read.
