# Decisions

Decisions the requirements don't settle. Requirements win over anything here.

## What users see and do

- **Giving a name.** The first time a person opens the app they see a "Welcome" box asking for their name; nothing else is shown until they give one. Their name then shows top right ("You are Ann") with a "Change name" link. The browser remembers it, so a reload doesn't ask again. A name is required and at most 100 characters (the requirements set no limit).
- **Navigation.** A top bar with Requirements, Processes, Actors. The app opens on the Requirements list.
- **Lists.** Requirements are ordered by reference number (oldest first); actors and processes by name, A to Z. Clicking anywhere on a row opens it. An empty list says so ("There are no requirements yet." / "No requirements match.").
- **Search and status filter** on the Requirements list apply as you type or choose; "All statuses" shows every status. Search ignores leading and trailing spaces.
- **Requirement screen.** One screen for new and existing. A new requirement shows Status as "Draft" fixed (not choosable), because a new requirement is always Draft; priority starts at Should. The process is chosen from a drop-down of existing processes with "(none)" for blank. Below the form, for an existing requirement: Discussion (oldest first, author and time, "Add a comment" box), then Change history (newest first; each entry shows who, when, and a Detail / Before / After table, or "Created the requirement."). Blank values in the history show as "(blank)"; the process is shown by its name as it was at the time.
- **Save and Cancel.** Save keeps the person on the screen (a new requirement moves to its own screen once it has a reference). Saving with nothing changed says "Nothing had changed, so there was nothing to save." Cancel throws away the typing and goes back to the list, on every screen. On the actor and process screens, a successful save also returns to the list.
- **Refused saves.** A red banner "Nothing was saved. Please correct the details marked below." and each problem in plain words directly under its detail. The typing is kept.
- **Someone else saved first.** The person sees a message that someone else changed it first, a "How it is now" box with the current values, and their own typing still in the form. "Start again from how it is now" loads the current values into the form so they can redo their change. "Same thing" means the same actor, process or requirement: two people changing different details of the same requirement at the same time also get this message (the second one is told). Adding comments never conflicts.
- **Removing.** Actor and process screens have a "Remove" button. When removal is blocked, the message names the processes (for an actor) or the requirements with reference and title (for a process). Removing something that someone else changed since it was opened is refused the same way as a save. There is no confirmation dialog.
- **Process screen** shows the actors as checkboxes (at least one must be ticked), and lists the requirements that belong to the process. The actor screen lists the processes that involve it.
- **Text rules.** Leading and trailing spaces are removed from every text; text that is only spaces counts as empty. Lengths are counted in characters as people see them (an emoji counts as one). Name uniqueness ignores upper and lower case in all languages.
- **Statuses.** Any status can be changed to any other, including back from Rejected.
- **Dates and times** are shown as `yyyy-MM-dd HH:mm UTC`.
- **Wording of priorities** is exactly Must, Should, Could, Won't.

## Technology

- .NET 10 (current LTS), C#, ASP.NET Core, Blazor Web App with global interactive server rendering (`<Routes @rendermode="InteractiveServer">`), EF Core 10 with SQLite (`Microsoft.EntityFrameworkCore.Sqlite` 10.0.16, `Microsoft.EntityFrameworkCore.Design` for migrations). No other libraries.
- `dotnet-ef` is a local tool (`dotnet-tools.json`) used to generate migrations; `Database.Migrate()` runs at startup. Initial migration: `InitialCreate`.
- Database file `workbook.db` in `QF_SPIKE_DATA_DIR` (default `./data`, resolved against the current folder). WAL journal mode is turned on at startup.
- Port 5100 is set in `Properties/launchSettings.json` (used by `dotnet run`). It is not set in `appsettings.json`, so `ASPNETCORE_URLS` can override it.
- One `WorkbookService` (singleton) holds every rule and is used by both the Blazor screens and the minimal-API endpoints. It uses `IDbContextFactory` and a short-lived context per action.
- **Concurrency.** All writes run one at a time behind a single in-process lock (`SemaphoreSlim`), which makes uniqueness, "in use" and version checks exact. Each actor, process and requirement has an integer `Version`, incremented on every save that changes it; a save or delete whose version differs is refused (optimistic concurrency, record level). This assumes one app process, which matches "runs on one machine".
- **Unique names** are enforced by a unique index on an upper-cased copy of the name (`NameKey`), plus a friendly check before saving.
- **References.** The requirement number is the table's primary key with SQLite `AUTOINCREMENT`, which never reuses numbers; the reference `REQ-n` is computed from it and never stored or editable.
- Enums are stored as text (`Must`, `Wont`, `Draft`, ...) so data stays readable across versions. Times are stored in UTC.
- Change records are a `ChangeRecords` table with a child `ChangeDetails` table (detail, before, after as text). Comments and change records have no update or delete path in the code; foreign keys from them to requirements are `Restrict`.
- Process–actor links are a join table `ProcessActor`: deleting a process cascades to its links (RULE-4); deleting an actor that still has links is restricted (RULE-2 backstop).
- **Name in the API.** `POST /api/session` stores a session row (id, name) in the database and returns its id; changing requests send it in the `X-Session-Id` header. Sessions survive restarts. The screens use the same session, remembered in the browser via `ProtectedLocalStorage`.
- **API error shape**: `400 invalid` with `errors` per detail, `401 no_name`, `404 not_found`, `409 in_use`, `409 changed_by_someone_else` with `current`.
- `EnableSourceControlManagerQueries`/`EnableSourceLink` are off in the project file: the surrounding git repository uses an object format the SDK's source-link task cannot read, which broke the build.
- EF Core SQL logging is lowered to Warning.
