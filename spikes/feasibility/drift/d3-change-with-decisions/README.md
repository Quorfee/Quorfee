# Business Analysis Workbook (spike, stack A: .NET)

Keeps actors, processes and requirements, with a discussion and a change history per requirement.
Blazor Web App (interactive server) + ASP.NET Core + EF Core + SQLite. Local testing only.

## Running

```
dotnet run
```

from this folder starts it at <http://localhost:5100>. The database file `workbook.db` lives in the folder named by
`QF_SPIKE_DATA_DIR` (default `./data`, created if missing). An empty folder starts the app with no data.
Migrations are applied automatically at start-up, so existing data is kept across upgrades.

To use another port: `dotnet run --no-launch-profile -- --urls http://localhost:5303`.

To add a migration after changing the model: `dotnet tool restore && dotnet ef migrations add <Name> -o Data/Migrations`.

## HTTP API (test hook)

All bodies are JSON (`Content-Type: application/json`), names in camelCase. Everything the screens do is here.

### The person's name

Every action that changes something needs the person's name; reading doesn't.
Give it either per request in the `X-User-Name` header (percent-encode it if it has non-ASCII characters), or once with:

| Method | Path | Body | Result |
|---|---|---|---|
| POST | `/api/session` | `{"name": "Ann"}` | `200 {"name"}`; sets cookie `qf_name` |
| GET | `/api/session` | | `200 {"name": "Ann" or null}` |
| DELETE | `/api/session` | | forgets the name (cookie) |

A name is required, on one line, at most 80 characters; surrounding spaces are dropped.

### Actors

| Method | Path | Body | Result |
|---|---|---|---|
| GET | `/api/actors` | | list in name order: `[{id, name, description, processCount, processes:[{id,name}], version}]` |
| GET | `/api/actors/{id}` | | one actor |
| POST | `/api/actors` | `{name, description?}` | `201` actor |
| PUT | `/api/actors/{id}` | `{name, description?, version}` | `200` actor |
| DELETE | `/api/actors/{id}?version=n` | | `200 {"removed": actor}`; `version` optional (checked if given) |

### Processes

| Method | Path | Body | Result |
|---|---|---|---|
| GET | `/api/processes` | | list in name order: `[{id, name, description, actors:[{id,name}], requirementCount, version}]` |
| GET | `/api/processes/{id}` | | one process |
| POST | `/api/processes` | `{name, description?, actorIds:[...]}` | `201` process |
| PUT | `/api/processes/{id}` | `{name, description?, actorIds, version}` | `200` process |
| DELETE | `/api/processes/{id}?version=n` | | `200 {"removed": process}` |

### Requirements

`{ref}` is the reference (`REQ-3`) or just its number (`3`).

| Method | Path | Body | Result |
|---|---|---|---|
| GET | `/api/requirements?search=&status=` | | `[{reference, number, title, priority, status, processId, processName}]` in reference order. `search` matches title or statement ignoring case; `status` one of the statuses |
| GET | `/api/requirements/{ref}` | | `{reference, number, title, statement, rationale, priority, status, processId, processName, version}` |
| POST | `/api/requirements` | `{title, statement, rationale?, priority?, status?, processId?}` | `201` requirement. Priority defaults to `Should`; status is always `Draft` (anything else is refused) |
| PUT | `/api/requirements/{ref}` | `{title, statement, rationale?, priority, status, processId?, version}` | `200` requirement. Replaces every editable detail; `processId: null` means no process. A save with nothing changed adds no change record and keeps the version |
| GET | `/api/requirements/{ref}/comments` | | `[{id, text, author, writtenAt}]` oldest first |
| POST | `/api/requirements/{ref}/comments` | `{text}` | `201` comment |
| GET | `/api/requirements/{ref}/history` | | `[{id, changedBy, changedAt, created, changes:[{detail, before, after}]}]` newest first. `detail` is `Title`, `Statement`, `Rationale`, `Priority`, `Status` or `Process` (process by name; `null` = none) |
| GET | `/api/options` | | `{priorities:["Must","Should","Could","Won't"], statuses:[...]}` |

Priority accepts `Won't` or `Wont` in any case and is returned as `Won't`. Times are UTC (ISO 8601, `Z`).

### Errors

Nothing is saved when an error is returned. Body: `{error, message, ...}`.

| Status | `error` | Extra | When |
|---|---|---|---|
| 400 | `invalid` | `errors: {field: message}` | a detail is wrong (fields: `name`, `description`, `actorIds`, `title`, `statement`, `rationale`, `priority`, `status`, `processId`, `text`, `version`) |
| 401 | `name_required` | | no (valid) person name given |
| 404 | `not_found` | | no such item |
| 409 | `conflict` | `current`: the item as it is now | someone else changed it since `version` (NEED-2); resend with `current.version` |
| 409 | `blocked` | `blockers`: process names (RULE-2) or requirement references (RULE-3) | removal not allowed |

`PUT` needs the `version` you started from (missing → 400 on `version`).
