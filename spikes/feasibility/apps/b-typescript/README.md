# Business Analysis Workbook (spike, stack B: TypeScript)

Keeps actors, processes and requirements, with a discussion and a change history per requirement. Built for the M0-05 feasibility spike; local testing only.

## Running

```sh
npm install
npm start          # builds, then serves http://localhost:5200
```

- Data folder: `QF_SPIKE_DATA_DIR` (default `./data`). An empty or missing folder starts the app with no data. All data is in `workbook.json` in that folder. Data from an older version of the app is upgraded when the app starts (the old file is kept as `workbook.json.v<n>.bak`).
- `PORT` overrides the port (default 5200).
- Needs Node.js 22 or later.

Layout: `src/server` (Node `http` server, rules, storage), `src/client` (React screens), `src/shared` (types used by both), `public` (page and styles). `npm start` compiles to `dist/`.

## HTTP API

All bodies are JSON. Base path `/api`.

### Your name

Every request that changes something (`POST`, `PUT`, `DELETE`) must carry the person's name in the header
`X-User-Name`, percent-encoded UTF-8 (e.g. `X-User-Name: Ana%20Lima`). Without it the answer is `401 {"error":"no_name"}`.
The name is used as the author of comments and changes.

| Method and path | Body | Answer |
|---|---|---|
| `POST /api/session` | `{"name"}` | `200 {"name","header","headerValue"}`: checks a name (required, at most 80 characters, trimmed) and returns it with the header to send. This is the "give your name" action of the start screen; the server keeps no session. |
| `GET /api/session` | | `200 {"name"}`: the name in the header, or `null`. |

### Actors

| Method and path | Body | Answer |
|---|---|---|
| `GET /api/actors` | | `200 [ {id,name,description,version,processCount} ]`, by name |
| `POST /api/actors` | `{name, description?}` | `201` actor detail |
| `GET /api/actors/:id` | | `200 {id,name,description,version,processCount,processes:[{id,name}]}` |
| `PUT /api/actors/:id` | `{version, name?, description?}` | `200` actor detail. Missing fields keep their value. |
| `DELETE /api/actors/:id?version=n` | | `204`. `409 blocked` if any process involves it (RULE-2). `version` optional. |

### Processes

| Method and path | Body | Answer |
|---|---|---|
| `GET /api/processes` | | `200 [ process ]`, by name |
| `POST /api/processes` | `{name, description?, actorIds:[number]}` | `201` process |
| `GET /api/processes/:id` | | `200 {id,name,description,version,actorIds,actors:[{id,name}],requirements:[{reference,title}]}` |
| `PUT /api/processes/:id` | `{version, name?, description?, actorIds?}` | `200` process |
| `DELETE /api/processes/:id?version=n` | | `204`. `409 blocked` if any requirement belongs to it (RULE-3). Its actor links go with it; actors stay (RULE-4). |

### Requirements

`:ref` is the reference, e.g. `REQ-3` (a bare `3` also works).

| Method and path | Body | Answer |
|---|---|---|
| `GET /api/requirements?search=&status=` | | `200 [ {reference,title,priority,status,processId,processName} ]`, by reference number. `search` matches title or statement, any case; `status` is one status. |
| `POST /api/requirements` | `{title, statement, rationale?, priority?, processId?}` | `201` requirement detail. Priority defaults to `Should`; status is always `Draft` (sending another status is refused). |
| `GET /api/requirements/:ref` | | `200 {reference,title,statement,rationale,priority,status,processId,processName,version,comments,history}` (`rationale` is `""` when there is none) |
| `PUT /api/requirements/:ref` | `{version, title?, statement?, rationale?, priority?, status?, processId?}` | `200` detail. `processId: null` clears the process; `rationale: ""` clears the rationale. Missing fields keep their value. A save that changes nothing adds no change record and keeps the version. |
| `GET /api/requirements/:ref/comments` | | `200 [ {id,text,author,writtenAt} ]`, oldest first |
| `POST /api/requirements/:ref/comments` | `{text}` | `201` requirement detail |
| `GET /api/requirements/:ref/history` | | `200 [ {id,changedBy,changedAt,created,changes:[{detail,before,after}]} ]`, newest first |

Limits: title at most 100 characters, statement 4000, rationale 1000 (optional). A title longer than 100 characters saved by version 1 of the app is kept and accepted unchanged on later saves; a new or changed title must fit. In history, an empty rationale shows as `null`.

Values: priority `Must | Should | Could | Won't`; status `Draft | Proposed | Accepted | Rejected` (matched ignoring case). In history, `detail` is `title | statement | rationale | priority | status | process`; for `process`, `before`/`after` are process names (or `null`). A creation record has `created: true` and no `changes`. Times are ISO 8601 UTC.

### Errors

Every refusal saves nothing and answers `{"error", "message", ...}`:

| Status | `error` | Meaning |
|---|---|---|
| 400 | `validation` | `fieldErrors` maps each wrong detail (`name`, `description`, `actorIds`, `title`, `statement`, `rationale`, `priority`, `status`, `processId`, `text`) to a plain-words reason. |
| 400 | `bad_request` | Body not JSON, or `version` missing on a `PUT`. |
| 401 | `no_name` | No `X-User-Name`. |
| 404 | `not_found` | No such record or action. |
| 409 | `conflict` | `version` is not the latest: someone else saved first. `current` holds the record as it is now; send the change again with `current.version`. |
| 409 | `blocked` | A removal is not allowed. `blockedBy` lists the processes or requirements in the way; `message` names them. |

### Two people at once

Actors, processes and requirements each carry a `version` that goes up on every save that changes something. A `PUT` (and a `DELETE` that gives `version`) is accepted only if its `version` is the current one; otherwise it is refused with `409 conflict` and the current record. Saves to different records never interfere. Comments need no version.
