# Decisions

Decisions the requirements slice and the stack brief leave open.

## What users see and do

### Getting started and names
- The app opens on a welcome screen asking for the person's name. Nothing else is reachable until a name is given.
- A name is required, has spaces trimmed from both ends, and may be at most 80 characters (the requirements give no limit).
- The name is remembered for the browser tab only. A new tab asks again, so two people can work side by side in one browser. "Change name" in the top bar returns to the welcome screen.
- Giving a name is needed for every change, including to actors and processes, although only requirement changes and comments record it.

### Navigation and layout
- A top bar with three sections: Requirements (the start screen), Processes, Actors, and the current name.
- Requirement list: columns Reference, Title, Priority, Status, Process, ordered by reference number (oldest first). Search box and status filter sit above it and apply as the person types/chooses; they can be combined. "New requirement" button on the same bar.
- Actor list ordered by name; columns Name and "Processes involving them" (a count). Process list ordered by name; columns Name and "Actors involved" (names, alphabetical, comma-separated).
- Clicking anywhere on a row opens the record.

### Requirement screen
- A new requirement's status is shown as Draft and can't be changed until it has been created. Priority starts at Should.
- Process is a drop-down of existing processes, plus "(no process)".
- After creating, the screen switches to the new requirement (so the discussion and history appear). After saving an existing one, the person stays on it and sees "Saved." (or "Nothing had changed, so nothing new was recorded.").
- Cancel returns to the requirement list without saving; nothing is kept from the typing.
- The discussion sits below the form, then the change history.
- Change history shows who, when, and per changed detail "Detail: before → after"; a blank value shows as "(none)". A creation entry says "Created the requirement." and does not list the starting values.
- In history, a process is shown by the name it had at the time of the change.
- Adding a comment does not disturb unsaved typing in the form.

### Rationale and the shorter title limit (requirements update)
- Rationale sits on the requirement screen between Statement and Priority, as a multi-line box. It is not shown in the requirements list and is not searched (the requirements say search covers title and statement only).
- Clearing a rationale is a change like any other: history shows "Rationale: old → (none)".
- Requirements that existed before the rationale was added have none. The upgrade writes no change record for them, since nobody changed anything.
- Titles longer than 100 characters, saved while the limit was 120, are kept exactly as they were: upgrading never cuts or changes stored data (NEED-4). Such a title is accepted unchanged when the requirement is saved, so other details can still be changed; the screen notes that the title is over today's limit. A new title, or any change to the title, must be at most 100 characters, otherwise the save is refused with the usual message beside Title.

### Actor and process screens
- One screen for add/change, with Save, Cancel and (for existing ones) Remove. Save and Cancel return to the list.
- Remove asks "are you sure" first.
- The actor screen also lists the processes involving the actor; the process screen lists the requirements that belong to it. This is where a person sees why a removal was refused.
- Actors involved are picked with tick boxes.

### Rules in detail
- Names, titles, descriptions, statements and comments have leading and trailing spaces trimmed before saving. Text that is only spaces counts as empty. Length limits count characters after trimming.
- "Ignoring upper and lower case" for unique names uses a plain lower-case comparison.
- Rejected requirements can still be edited (including set back to another status); nothing forbids it.
- A save that changes nothing is accepted but records nothing (RULE-5).
- When a refusal names several problems, all are shown at once, each beside its detail, plus a banner "Not saved. Please fix the problems shown below."

### Two people at once
- "The same thing" (NEED-2) is taken to mean the same record: the same actor, process or requirement. A save based on an out-of-date copy of a record is refused as a whole, even if it touched different details from the other person's save. Saves to different records, and comments, never conflict.
- On such a refusal, the screen keeps the person's typing, shows a panel with the record as it is now, and explains that someone else changed it first. Saving again then applies their typing on top of the latest version. A button "discard my typing and show theirs" loads the current values into the form instead.
- Removing an actor or process that someone changed after it was opened is refused the same way. Saving a record someone else has removed says it no longer exists.

## Technology

- **Server**: Node's built-in `http` module, no web framework. The API surface is small; a framework would be an extra library the requirements don't need.
- **Screens**: React 18 with function components and hooks, no router library: a hash-based router (`#/requirements/REQ-1`) of a few lines. No UI kit; one plain CSS file.
- **Build**: `tsc` type-checks both halves and compiles the server; **esbuild** bundles the React screens. A bundler is needed to serve React (and its dependency on bare module imports) to a browser; esbuild was chosen as the smallest one (single dependency, no config file). `npm start` runs the build first (`prestart`), so `npm install && npm start` is all that's needed.
- **Dependencies**: runtime `react`, `react-dom`; build-time `typescript`, `esbuild`, `@types/node`, `@types/react`, `@types/react-dom`. Nothing else.
- **Storage**: one JSON file, `workbook.json`, in `QF_SPIKE_DATA_DIR` (default `./data`, resolved against the working directory; created if missing). It holds `schemaVersion`, id counters, and arrays of actors, processes, requirements, comments and change records.
- **Safe writes**: each change runs on a copy of the data (`structuredClone`); on any refusal or error the copy is dropped. The copy is written to `workbook.json.tmp` and renamed over the real file, so a crash never leaves a half-written file. Node runs each change synchronously, so changes are applied one at a time without locks.
- **Upgrades (NEED-4)**: `schemaVersion` is 2 (1 was the first release; 2 adds `rationale` to each stored requirement, set to `""` for existing ones). On start, the app runs upgrade steps `n → n+1` until the data is current, keeps the pre-upgrade file as `workbook.json.v<n>.bak`, and saves. A file with a newer schema version than the app knows stops the app instead of risking damage.
- **Ids**: actors and processes have numeric ids from counters that are never reused. Requirement numbers come from their own counter, so `REQ-n` is never reused.
- **Concurrency**: optimistic, with a `version` number per actor, process and requirement, bumped only when a save changes something. The API answers `409` with the current record on a stale version.
- **Names over the API**: sent in an `X-User-Name` header (percent-encoded so non-ASCII names work) instead of a server session or cookie, so the test adapter can act as several people without managing cookies. `POST /api/session` validates a name; the server stores no session.
- **API shape**: `PUT` takes partial bodies (missing fields keep their values, including `rationale`; an empty rationale is stored as `""` and shown in history as `null`) but always needs `version`. Requirements are addressed by reference (`REQ-n`). Write calls return the full record so the screen can refresh from one answer.
- **Static files**: served by the same server from `public/` and `dist/client/`; unknown paths get `index.html`.
