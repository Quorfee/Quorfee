# Decisions

Decisions the requirements don't settle.

## What users see and do

### Giving a name
- The person is asked for their name before seeing anything else. It is needed only for changes, but asking up front matches "when a person starts using the app, they give their name".
- The name is trimmed. It must not be blank and can be at most 80 characters.
- The browser remembers the name, so a person isn't asked again on every visit. "Change name" in the header asks again.
- Names are not unique and aren't checked against anything. Two people who give the same name look the same.

### Navigation and layout
- A header with three sections: Requirements, Processes, Actors. The person's name and "Change name" are on the right.
- The app opens on the requirements list.
- Each list has a "New …" button. Clicking a row opens that item's screen.
- After a new actor or process is saved, the app goes back to its list. After a new requirement is created, its screen opens so the discussion and history are available. After an existing item is saved, its screen stays open with "Saved."
- Cancel goes back to the list without saving. On the requirement screen, cancelling also discards typing that wasn't saved.

### Ordering
- Requirements are listed by reference number, lowest first.
- Actors and processes are listed by name, ignoring upper and lower case. The same order is used for the actors shown on a process and the processes shown for an actor.
- Comments are shown oldest first and change records newest first, as required. When two have the same time, the order in which they were added decides.

### Requirements list
- Search runs as the person types. It matches text anywhere in the title or statement, ignoring upper and lower case. Spaces at the start and end of the search text are ignored.
- The status filter offers "All statuses" plus the four statuses. Search and filter can be used together.
- If nothing matches, the list says "No requirements match". If there are no requirements at all, it says "There are no requirements yet".

### Requirement screen
- The reference is shown as plain text, never as a field the person can type in.
- Priority and status are drop-down lists. They start at Should and Draft for a new requirement. The process list starts with "(none)" and then lists every process by name.
- The discussion is a list of comments, each showing author, date and time, and text, followed by an "Add a comment" box. Adding a comment keeps any unsaved typing in the requirement's details.
- In the change history, "Created" entries say "Created the requirement." Change entries show a small table of detail, before and after. An empty value is shown as "(none)".
- For the process, the history records the process's name as it was when the change was made. It doesn't follow later renames.

### Validation and messages
- Text is trimmed at the start and end before it is checked and saved. A value that is only spaces counts as missing. Character limits apply to the trimmed text.
- A description left blank is stored as no description.
- Each problem is shown under the field it concerns. A message above the form says nothing was saved.
- Actor and process names are compared ignoring upper and lower case. The message names the existing item that has the same name.
- A process must have at least one actor chosen from checkboxes listing all actors. If there are no actors yet, the screen says so and links to adding one.

### Removing
- Actors and processes have a "Remove…" button that asks for confirmation inline ("Yes, remove" / "No, keep").
- A refused removal explains why and lists what is in the way: processes by name (RULE-2), requirements by reference (RULE-3).
- Requirements have no remove action. They are rejected instead.

### Two people at once
- Two saves conflict only when both change the same actor, process or requirement. Changes to different items never conflict.
- A process's actors belong to the process. Changing them is a change to the process, not to the actors.
- Adding a comment doesn't change the requirement. A comment never conflicts with an edit, and an edit never conflicts with a comment.
- When a save meets a conflict, the person sees: "Someone else changed this after you opened it. Nothing of yours was saved." Below that is a panel, "As it is now", showing the current values. The person's typing stays in the form. They can save again, which now applies to the current version, or choose "Start again from this" to load the current values into the form.
- Removing an item that someone else has changed since it was opened is refused in the same way.
- Saving something that someone else has removed in the meantime gives "This … no longer exists".
- Saving with no actual change is accepted quietly: no change record and no conflict.

### Dates and times
- Dates and times are shown in UTC, to the minute, as `2026-12-14 19:58 UTC`.

## Technology

- **.NET 10** (current LTS), C#, ASP.NET Core, Blazor Web App with global interactive server rendering (`dotnet new blazor -int Server -ai -e --no-https`). No styling framework: one small `app.css`.
- **EF Core 10.0.16 with SQLite** (`Microsoft.EntityFrameworkCore.Sqlite`, plus `Microsoft.EntityFrameworkCore.Design` at build time only, for migrations). No other libraries.
- **Database file** is `workbook.db` in `QF_SPIKE_DATA_DIR`, default `./data`, resolved against the current directory. The folder is created at start-up.
- **Migrations**: the initial migration is in `Data/Migrations`, and `Database.Migrate()` runs at start-up. Future versions add migrations, so existing data is kept (NEED-4).
- **One `Workbook` service** holds all the rules and is used by both the Blazor screens and the minimal-API endpoints, so the screens and the API behave the same. It creates a short-lived `DbContext` per action through `IDbContextFactory`, which is the pattern recommended for Blazor Server.
- **Writes are serialized** by one in-process `SemaphoreSlim`, so checks (unique names, "still in use", version) and saves never interleave. This is enough because the app runs as a single process on one machine.
- **Optimistic concurrency**: actors, processes and requirements each have an integer `Version`, configured as an EF concurrency token. The client sends back the version it read. A mismatch gives a conflict (HTTP 409 with the current state). Version is required on API updates and optional on deletes.
- **Unique names ignoring case**: each row stores `NameKey` (the name upper-cased with invariant culture) under a unique index. SQLite's `NOCASE` only folds ASCII, so it isn't used.
- **Requirement references**: a `Counters` row holds the last number handed out, and `Requirements.Number` has a unique index. Because requirements are never deleted, numbers are never reused. The reference `REQ-n` is computed, not stored.
- **Delete rules in the schema as well**: the requirement→process link, and the process–actor join row→actor link, use `Restrict`. The join row→process link uses `Cascade` (RULE-4). Comments and change records can't be deleted through the app, and the app offers no way to change them.
- **Change records** are one `ChangeRecords` row per save, with child `ChangeItems` rows (detail, before, after) stored as text.
- **Priority and status are stored as text** (`"Won't"` included), and the API uses the same values.
- **Times** are stored as UTC `DateTime` and returned as ISO 8601 with `Z`.
- **The person's name in the screens** is kept in `ProtectedLocalStorage` (encrypted browser local storage) and loaded after the first render. **The person's name in the API** comes from the `X-Person-Name` header (percent-decoded) or from the `qf-person` cookie set by `PUT /api/session`.
- **API errors** use one JSON shape: `code`, `message`, and `errors` keyed by request property name (camelCase).
- **Static web assets are served in every environment** (`UseStaticWebAssets()`), so the app works even when it isn't started in Development, for example `dotnet run --no-launch-profile`. The launch profile sets port 5100 and the Development environment, and doesn't open a browser.
- **Source Link is turned off** in the project (`EnableSourceLink` and `EnableSourceControlManagerQueries` set to false). The surrounding git repository uses an `objectformat` extension that the SDK's git task cannot read, and the build failed until this was done.
- **EF SQL command logging** is lowered to Warning in `appsettings.json` to keep the console readable.
