# Ideas

Ideas for where Quorfee could go beyond the current plan, kept so none is lost and none clutters the plan ([Change 0008](../../changes/0008-ideas-backlog.md)).

An idea here is **not a commitment**. It has no iteration, no date, no owning role, no priority and no estimate, and nobody is expected to work on it. It isn't a Feature, a Requirement or an acceptance criterion, and nothing in the plan may depend on one. Anyone may raise one: the owner, a contributor, or an AI session.

## An idea

One Markdown file per idea, named after it in lower-case kebab case: `backlog/ideas/<name>.md`. The folder is the list; there is no index to keep in step.

```markdown
# A short name for the idea

- **Raised:** 15 December 2026, by the owner, in conversation

What the idea is, in plain words, and why it might be worth having. As long or as short as it needs to be.
```

`Raised` says when, by whom (a person, or an AI session and the role it was acting for), and where it came up, with a link if there is one. Everything else is free text: a conversation can be summarised or quoted, and other ideas, idea documents or Features can be linked.

Ideas are written as freely as the conversation they came from. They may name a technology or use an example, since they are thoughts, not specifications. The rules for Features and Requirements apply when an idea is firmed into one.

## What happens to an idea

- **It stays** until someone chooses to do something with it. Anyone may add to it: a later thought, a link, a "this would also help with ...".
- **It is firmed into the plan** when the owner chooses: drafted as a Feature (or added to one), with Requirements and Tests, through the same gate as any other backlog change ([ISSUES.md](../../ISSUES.md), "Adding work"). The idea file then says so on one line, `- **Became:** <Feature ID>`, and stays as a record of where it came from. The Feature's spec is then the idea's one home.
- **It is set aside** when the owner decides against it: one line, `- **Set aside:** <date>, <why>`, so the same idea isn't raised again without knowing why.

Adding, extending or setting aside an idea is a pull request the owner merges, like any other change. It needs no Change record.

## Ideas raised during other work

An AI session that thinks of an idea while working on a Task doesn't add it to that Task's pull request: a pull request changes only what was asked for. It notes the idea under "Informers and challenges", marked **Idea** and needing no decision. The owner may then ask for it to be written here, in a pull request of its own.
