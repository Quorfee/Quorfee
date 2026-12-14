# Business Analysis Workbook (spike app A, .NET)

Actors, processes and requirements, with a discussion and change history per requirement.
Built with .NET 10 (LTS), ASP.NET Core, Blazor Web App (interactive server rendering), EF Core and SQLite.

## Run

```sh
dotnet run                                 # http://localhost:5100, database in ./data
QF_SPIKE_DATA_DIR=/some/empty/dir dotnet run   # start with no data
```

The database is the single file `workbook.db` in `QF_SPIKE_DATA_DIR` (default `./data`).
Pending EF Core migrations are applied automatically at start-up, so a newer version of the app
upgrades an existing database in place.

Limits: title 1–100 characters, statement 1–4000, rationale 0–1000 (characters as a person counts them).

### Changes in this version

- Requirements have a new optional **rationale** (at most 1000 characters), shown and edited on the requirement
  screen, returned and accepted by the API, and recorded in the change history like the other details.
- The title limit is now **100** characters (was 120).
- Upgrading: migration `AddRequirementRationale` adds an empty rationale column; every existing actor, process,
  requirement, comment and change record is kept unchanged. Existing requirements have no rationale. A title of
  101–120 characters saved by the previous version is kept as it is, but the requirement can't be saved again
  until its title is shortened to 100 or fewer (the save is refused with the usual `title` error).

Screens: `/requirements` (also `/`), `/requirements/new`, `/requirements/{n}`, `/actors`, `/actors/new`,
`/actors/{id}`, `/processes`, `/processes/new`, `/processes/{id}`. The first visit asks for your name.

## HTTP API (test hook)

JSON in and out, everything under `/api`. It offers every action the screens offer.

### Giving your name

Every action that changes something needs the person's name. Either:

- `POST /api/session` `{"name": "Ann"}` → `200 {"name":"Ann"}` and sets cookie `qf_name` (send it back on later calls), or
- send header `X-User-Name: Ann` on each call (takes precedence over the cookie).

`GET /api/session` → `{"name": "Ann" | null}`; `DELETE /api/session` forgets it.
A change without a name → `401 {"error":"nameRequired","message":...}`. Reads need no name.

### Actors

| Call | Body | Result |
|---|---|---|
| `GET /api/actors` | | `[{id,name,description,processCount,version}]`, by name |
| `GET /api/actors/{id}` | | one actor |
| `POST /api/actors` | `{name, description?}` | `201` actor |
| `PUT /api/actors/{id}` | `{name, description?, version}` | `200` actor |
| `DELETE /api/actors/{id}?version=n` | | `204`; `version` optional (checked if given) |

### Processes

| Call | Body | Result |
|---|---|---|
| `GET /api/processes` | | `[{id,name,description,actors:[{id,name}],version}]`, by name |
| `GET /api/processes/{id}` | | one process |
| `POST /api/processes` | `{name, description?, actorIds:[...]}` | `201` process |
| `PUT /api/processes/{id}` | `{name, description?, actorIds, version}` | `200` process |
| `DELETE /api/processes/{id}?version=n` | | `204` (its actor links go too; actors stay) |

### Requirements

`{ref}` is the reference (`REQ-3`) or just its number (`3`).

| Call | Body | Result |
|---|---|---|
| `GET /api/requirements?search=text&status=Draft` | | rows `[{id,reference,title,priority,status,processId,processName}]` by reference number; both filters optional; search is case-insensitive over title and statement |
| `GET /api/requirements/{ref}` | | `{id,reference,title,statement,rationale,priority,status,processId,processName,version,comments,history}` |
| `POST /api/requirements` | `{title, statement, rationale?, priority?, processId?}` | `201` requirement. Priority defaults to `Should`; status is always `Draft` (sending another status is refused) |
| `PUT /api/requirements/{ref}` | `{title, statement, rationale?, priority, status, processId, version}` | `200` requirement. Send all details; `processId: null` = no process. `rationale: null` or `""` = no rationale; leaving `rationale` out keeps the current one |
| `GET /api/requirements/{ref}/comments` | | comments, oldest first `[{id,text,author,writtenAt}]` |
| `POST /api/requirements/{ref}/comments` | `{text}` | `201` comment |
| `GET /api/requirements/{ref}/history` | | change records, newest first `[{id,changedBy,changedAt,created,changes:[{detail,before,after}]}]` |
| `GET /api/choices` | | priorities, statuses and new-requirement defaults |

Priority values: `Must`, `Should`, `Could`, `Won't` (`Wont` is accepted too). Status values: `Draft`,
`Proposed`, `Accepted`, `Rejected` (case-insensitive). Times are UTC, ISO 8601. In change records,
`detail` is `Title`, `Statement`, `Rationale`, `Priority`, `Status` or `Process` (process given by name; `null` = none).
There is no delete for requirements, comments or change records.

### Versions and errors

Every actor, process and requirement carries `version`. Send back the version you last read when you change
it. If someone saved it in between, nothing is saved and you get `409 {"error":"stale","message",
"current": <the thing as it is now>}`; re-apply your change on `current.version`.

| Status | Body |
|---|---|
| `400` | `{"error":"invalid","message","errors":{"<field>":"<plain-words problem>"}}` – fields: `name`, `description`, `actors`, `title`, `statement`, `rationale`, `priority`, `status`, `process`, `text`, `version` |
| `401` | `{"error":"nameRequired","message"}` |
| `404` | `{"error":"notFound","message"}` |
| `409` | `{"error":"stale","message","current"}` – changed by someone else first |
| `409` | `{"error":"inUse","message","blockers":[{id,name}]}` – actor still involved in processes, or process still has requirements |

### Quick example

```sh
B=http://localhost:5100/api; H='Content-Type: application/json'
curl -s -X POST $B/actors -H "$H" -H 'X-User-Name: Ann' -d '{"name":"Customer"}'
curl -s -X POST $B/processes -H "$H" -H 'X-User-Name: Ann' -d '{"name":"Approve an expense claim","actorIds":[1]}'
curl -s -X POST $B/requirements -H "$H" -H 'X-User-Name: Ann' -d '{"title":"Fast","statement":"Claims are approved within a day.","processId":1}'
curl -s -X PUT $B/requirements/REQ-1 -H "$H" -H 'X-User-Name: Bob' -d '{"title":"Fast","statement":"Claims are approved within a day.","priority":"Must","status":"Proposed","processId":1,"version":1}'
```

## Changing the data model

Add a migration (needs the `dotnet-ef` tool, version 10):
`dotnet ef migrations add <Name> -o Data/Migrations`. It is applied on the next start.
