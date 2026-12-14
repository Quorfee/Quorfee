# Test adapters

One thin adapter per stack turns the domain steps in [`../tests/domain/tests.mjs`](../tests/domain/tests.mjs) into calls on that app's HTTP API. The domain tests never see a URL, a status code or a JSON shape. Those belong to the adapter.

Adapters are plain JavaScript modules for Node.js (22 or later), with no packages to install. Run them with [`../tests/run.mjs`](../tests/run.mjs).

## The interface

An adapter module exports `create(options)`, which returns an **app**:

| Member | Does |
|---|---|
| `start()` | Starts the app with an empty data folder (or `options.dataDir`), and waits until it answers |
| `stop()` | Stops it |
| `restart()` | Stops and starts it on the same data |
| `person(name)` | Returns a **person** using the app, who has given that name |

A **person** offers the domain actions. Every action that can be refused returns a **result**: `{ ok: true, value }` or `{ ok: false, kind, message, current }`, where

- `kind` is `invalid` (a detail is wrong), `in-use` (RULE-2, RULE-3), `conflict` (NEED-2), `not-found` or `not-allowed` (no such action);
- `message` is all the wording the app gave, joined into one string, so a test can check it names the right detail;
- `current` is what the app shows as the thing is now, for a conflict.

| Action | Value on success |
|---|---|
| `addActor({ name, description })` | the actor |
| `changeActor(name, { name, description })` | the actor |
| `removeActor(name)` | |
| `actors()` | `[{ name, description, processCount }]` (not a result) |
| `addProcess({ name, description, actors })` (actor names) | the process |
| `changeProcess(name, { name, description, actors })` | the process |
| `removeProcess(name)` | |
| `processes()` | `[{ name, description, actors }]` (not a result) |
| `createRequirement({ title, statement, rationale, priority, status, process })` | the requirement |
| `open(reference)` | the requirement as shown, with whatever the app needs to detect a conflict (not a result) |
| `save(opened, changes)` | the requirement |
| `requirements({ search, status })` | `[{ reference, title, priority, status, process }]` (not a result) |
| `addComment(reference, text)` | the comment |
| `discussion(reference)` | `[{ author, text, writtenAt }]` as shown (not a result) |
| `history(reference)` | `[{ by, at, created, changes: [{ detail, before, after }] }]` as shown, newest first (not a result) |
| `tryChangeReference(reference, newReference)` | should be refused |
| `tryDeleteRequirement(reference)` | should be refused |
| `tryEditComment(reference, index, text)`, `tryDeleteComment(reference, index)` | should be refused |

A requirement is `{ reference, title, statement, rationale, priority, status, process }`, with `process` as the process's name or `null`. Priorities and statuses use the words in the requirements: `Must`, `Should`, `Could`, `Won't`, `Draft`, `Proposed`, `Accepted`, `Rejected`. In a change, `detail` is one of `title`, `statement`, `rationale`, `priority`, `status`, `process`, and a process before or after is its name or `null`.

The `try…` actions check that the app offers no way to do something. Through an API that means: the obvious request is refused or has no effect. The adapter says which of those it saw.
