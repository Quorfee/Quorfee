# Business Analysis Workbook (feasibility spike, stack A: .NET)

Keeps track of **actors**, the **processes** they take part in, and the **requirements** raised against them,
with a discussion and a change history for each requirement.

Stack: .NET 10 (LTS), ASP.NET Core, Blazor Web App (interactive server rendering), Entity Framework Core 10, SQLite.

## Running it

```sh
dotnet run
```

from this folder starts the app at <http://localhost:5100>.

- The database file `workbook.db` lives in the folder named by the environment variable `QF_SPIKE_DATA_DIR`
  (default `./data`, relative to the folder the app is started from). The folder is created if missing.
  An empty folder starts the app with no data.
- Database migrations are applied automatically on start, so upgrading the app keeps existing data.
- To create a new migration after changing the model: `dotnet tool restore` then
  `dotnet tool run dotnet-ef migrations add <Name> -o Data/Migrations`.

## Layout

| Path | What |
|---|---|
| `Data/` | Entities, `WorkbookDb` (EF Core), `Migrations/` |
| `Services/WorkbookService.cs` | Every action and rule; used by both the screens and the API |
| `Api/ApiEndpoints.cs` | The HTTP API under `/api` |
| `Components/` | Blazor screens |

## HTTP API (testing hook)

JSON in and out (camelCase). All actions the screens offer are available.

### Giving your name

| Method and path | Body | Result |
|---|---|---|
| `POST /api/session` | `{"name": "Ann"}` | `201 {"sessionId": "<guid>", "name": "Ann"}` |
| `GET /api/session` | | `200 {"sessionId", "name"}` for the session in the header |

Every request that **changes** something (POST, PUT, DELETE other than `POST /api/session`) must carry the header
`X-Session-Id: <sessionId>`. Without a valid one the answer is `401 {"code": "no_name", "message": ...}`.
The session's name is recorded as the author of comments and change records. Reads need no header.

### Actors

| Method and path | Body | Result |
|---|---|---|
| `GET /api/actors` | | `200 [{id, name, description, processCount, version}]`, ordered by name |
| `GET /api/actors/{id}` | | `200 {id, name, description, version, processes: [{id, name}]}` |
| `POST /api/actors` | `{name, description?}` | `201` actor |
| `PUT /api/actors/{id}` | `{name, description?, version}` | `200` actor |
| `DELETE /api/actors/{id}?version=n` | | `204`; `409 in_use` while a process involves it (`blockers` = process names) |

### Processes

| Method and path | Body | Result |
|---|---|---|
| `GET /api/processes` | | `200 [{id, name, description, version, actors: [{id, name}], requirements: []}]`, ordered by name |
| `GET /api/processes/{id}` | | `200` process; `requirements` lists the references belonging to it |
| `POST /api/processes` | `{name, description?, actorIds: [1, 2]}` | `201` process |
| `PUT /api/processes/{id}` | `{name, description?, actorIds, version}` | `200` process |
| `DELETE /api/processes/{id}?version=n` | | `204`; `409 in_use` while requirements belong to it (`blockers` = references) |

### Requirements

`{reference}` in a path is `REQ-12` (or just `12`).

| Method and path | Body | Result |
|---|---|---|
| `GET /api/requirements?search=text&status=Draft` | | `200 [{number, reference, title, priority, status, processId, processName, version}]`, ordered by reference number. `search` matches title or statement ignoring case; `status` keeps one status. Both optional. |
| `GET /api/requirements/{reference}` | | `200 {number, reference, title, statement, rationale, priority, status, processId, processName, version, comments: [...], history: [...]}` |
| `POST /api/requirements` | `{title, statement, rationale?, priority?, processId?}` | `201` requirement. Priority defaults to `Should`; status is always `Draft` (sending any other status is refused). |
| `PUT /api/requirements/{reference}` | `{title, statement, rationale, priority, status, processId, version}` | `200` requirement. A full replacement: a missing/null `rationale` or `processId` clears it. |
| `GET /api/requirements/{reference}/comments` | | `200 [{id, text, author, writtenAt}]`, oldest first |
| `POST /api/requirements/{reference}/comments` | `{text}` | `201` comment |
| `GET /api/requirements/{reference}/history` | | `200 [{id, changedBy, changedAt, created, changes: [{detail, before, after}]}]`, newest first |
| `GET /api/choices` | | `200 {priorities: ["Must","Should","Could","Won't"], statuses: ["Draft","Proposed","Accepted","Rejected"]}` |

Priority accepts `Must`, `Should`, `Could`, `Won't` (also `Wont`), ignoring case. Status accepts the four statuses ignoring case.
In history, `detail` is one of `Title`, `Statement`, `Rationale`, `Priority`, `Status`, `Process`; `before`/`after` are
the values as text (`null` = blank; for Process, the process name). A creation record has `created: true` and no changes.
Times are UTC, ISO 8601.

### Refusals

Nothing is saved when an action is refused.

| Status | Body | When |
|---|---|---|
| `400` | `{"code": "invalid", "message", "errors": {"<detail>": "<plain words>"}}` | A detail is wrong. Keys: `name`, `description`, `actorIds`, `title`, `statement`, `rationale`, `priority`, `status`, `processId`, `text`, `version`. |
| `401` | `{"code": "no_name", "message"}` | No name given (missing or unknown `X-Session-Id`). |
| `404` | `{"code": "not_found", "message"}` | The thing doesn't exist (or was removed by someone else). |
| `409` | `{"code": "in_use", "message", "blockers": [...]}` | RULE-2 / RULE-3: removal blocked. |
| `409` | `{"code": "changed_by_someone_else", "message", "current": {...}}` | The `version` sent is not the current one: someone else saved first. `current` is the thing as it is now; send the change again with its `version`. |

### Versions (two people at once)

Every actor, process and requirement has a `version`. Updates must send the `version` they read (`PUT` without one is
refused with `400`); deletes may send it as `?version=n`. A save that changes nothing returns `200` with the
unchanged thing, keeps the version, and (for requirements) writes no change record. Adding a comment does not change
the requirement's version.
