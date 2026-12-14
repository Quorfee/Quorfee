# Business Analysis Workbook (spike, stack A: .NET)

Keeps track of actors, processes and requirements, with a discussion and a change history per requirement.
Blazor Web App (interactive server rendering), ASP.NET Core, Entity Framework Core, SQLite.

## Running it

```sh
dotnet run                       # http://localhost:5100
QF_SPIKE_DATA_DIR=/some/empty/dir dotnet run
```

- The database is one SQLite file, `workbook.db`, in the folder named by `QF_SPIKE_DATA_DIR` (default `./data`, relative to the folder you start it from). The folder is created if it doesn't exist; an empty folder starts the app with no data.
- Database migrations are applied automatically at start-up, so an existing database is upgraded in place.
- Requires the .NET 10 SDK.

## Screens

- **Requirements** (`/requirements`, also `/`): list with search and status filter; "New requirement".
- **Requirement** (`/requirements/new`, `/requirements/REQ-n`): edit, discussion, change history.
- **Processes** (`/processes`, `/processes/new`, `/processes/{id}`).
- **Actors** (`/actors`, `/actors/new`, `/actors/{id}`).

On first use the app asks for the person's name; the browser remembers it ("Change name" in the header).

## HTTP API

All under `/api`, JSON bodies (`Content-Type: application/json`), property names in camelCase.

### Giving the person's name

Every action that changes something needs the person's name. Give it in either way:

- the header `X-Person-Name: Ann` on each request (percent-encode non-ASCII names, e.g. `Zo%C3%AB`), or
- `PUT /api/session` (or `POST`) with `{"name": "Ann"}`, which sets a cookie `qf-person` used by later requests. The header wins if both are given.

| Method | Path | Purpose |
|---|---|---|
| GET | `/api/session` | `{"name": "Ann"}` or `{"name": null}` |
| PUT/POST | `/api/session` | Body `{"name"}`. Remember the name (cookie). |
| DELETE | `/api/session` | Forget the name. |
| GET | `/api/options` | `{"priorities": [...], "statuses": [...]}` |

### Actors

| Method | Path | Body / query | Result |
|---|---|---|---|
| GET | `/api/actors` | | list of actors, by name |
| GET | `/api/actors/{id}` | | actor |
| POST | `/api/actors` | `{"name", "description"?}` | 201 + actor |
| PUT | `/api/actors/{id}` | `{"name", "description"?, "version"}` | 200 + actor |
| DELETE | `/api/actors/{id}?version=n` | `version` optional | 204 |

Actor: `{"id", "name", "description", "version", "processCount", "processes": [{"id", "name"}]}`.

### Processes

| Method | Path | Body / query | Result |
|---|---|---|---|
| GET | `/api/processes` | | list of processes, by name |
| GET | `/api/processes/{id}` | | process |
| POST | `/api/processes` | `{"name", "description"?, "actorIds": [1, 2]}` | 201 + process |
| PUT | `/api/processes/{id}` | `{"name", "description"?, "actorIds", "version"}` | 200 + process |
| DELETE | `/api/processes/{id}?version=n` | `version` optional | 204 |

Process: `{"id", "name", "description", "version", "actors": [{"id", "name"}]}`.

### Requirements, comments, history

Requirements are addressed by reference, e.g. `REQ-7` (`7` and `req-7` also work).

| Method | Path | Body / query | Result |
|---|---|---|---|
| GET | `/api/requirements?search=text&status=Draft` | both optional | list of summaries, by reference number |
| GET | `/api/requirements/{ref}` | | requirement with comments and history |
| POST | `/api/requirements` | `{"title", "statement", "priority"?, "status"?, "processId"?}` | 201 + requirement |
| PUT | `/api/requirements/{ref}` | `{"title", "statement", "priority", "status", "processId", "version"}` | 200 + requirement |
| GET | `/api/requirements/{ref}/comments` | | comments, oldest first |
| POST | `/api/requirements/{ref}/comments` | `{"text"}` | 201 + comment |
| GET | `/api/requirements/{ref}/history` | | change records, newest first |

- Priority is one of `Must`, `Should`, `Could`, `Won't` (default `Should`); status one of `Draft`, `Proposed`, `Accepted`, `Rejected` (default `Draft`). Case is ignored; `Wont` is accepted for `Won't`.
- `processId: null` (or left out) means no process. A PUT replaces all editable details, so send them all.
- There is no delete: set the status to `Rejected`.

Summary: `{"reference", "title", "priority", "status", "processId", "processName"}`.
Requirement: summary fields plus `"statement"`, `"version"`, `"comments": [{"id", "text", "author", "writtenAt"}]`, `"history": [{"id", "changedBy", "changedAt", "kind", "changes": [{"detail", "before", "after"}]}]`.
`kind` is `Created` (with no `changes`) or `Changed`; `detail` is `Title`, `Statement`, `Priority`, `Status` or `Process` (process values are names; `null` means none). Times are UTC, ISO 8601.

### Versions and conflicts

Actors, processes and requirements carry a `version`. Send the version you last read with every PUT (it is required). If someone else saved in between, nothing is saved and you get **409** with `code: "conflict"` and `current` (the thing as it is now, with its new version); repeat your change with that version. Saving with no actual change succeeds without a new version or change record.

### Errors

| Status | Body |
|---|---|
| 400 | `{"code": "invalid", "message", "errors": {"title": ["Title is required."], ...}}`, keys are the body's property names |
| 400 | `{"code": "name-required", "message", "errors": {"person": [...]}}`, no name given |
| 404 | `{"code": "not-found", "message"}` |
| 409 | `{"code": "conflict", "message", "current"}`, someone else saved first |
| 409 | `{"code": "in-use", "message", "blockedBy": ["Approve an expense claim"]}`, removal refused (RULE-2: process names; RULE-3: requirement references) |

When something is refused, nothing is saved.
