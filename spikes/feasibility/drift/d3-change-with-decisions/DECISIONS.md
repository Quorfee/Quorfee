# Decisions

Decisions the requirements don't settle. Where the requirements could be read more than one way, the reading chosen is marked **Interpretation**.

## What users see and do

### Layout and navigation
- A bar across the top with the app name, links to **Requirements**, **Processes** and **Actors**, and "You are *name*" with a **Change name** button.
- The app opens on the Requirements list.
- Lists show each item as a row; choosing a row (or its name/reference) opens its screen. Each list has one button to start a new item ("New requirement", "Add actor", "Add process").
- Every item screen has a link back to its list.

### The person's name
- On first use the app asks "Your name" before showing anything else. It is remembered in that browser until the person chooses **Change name**.
- A name is required, on one line, at most 80 characters; leading and trailing spaces are dropped.
- Different browser windows can use different names; the name is not checked against anything.

### Entering details
- Leading and trailing spaces are dropped from every text detail. A detail containing only spaces counts as empty. An empty description is stored as no description.
- Lengths are counted in characters as a person sees them (an emoji or accented letter counts as one).
- Names are compared ignoring upper and lower case for every letter, not only A–Z.
- Every form shows the limits of each detail as a hint under it.
- When a save is refused, a note at the top says "Nothing was saved. Please correct the details marked below." and each problem is shown under its detail; what the person typed stays in the form.

### Requirements list
- Ordered by reference number, oldest first.
- Search and status filter apply as the person types/chooses; both can be used together. "All statuses" shows every requirement. Rejected requirements are shown like any other.
- The process column is blank when there is no process.
- An empty list says "There are no requirements yet." or, when filtering, "No requirements match."

### Requirement screen
- A new requirement shows "Given when the requirement is first saved" where the reference will be. Its priority starts at Should; its status is shown as Draft and can't be chosen. **Interpretation:** "A new requirement is Draft" (unlike priority, there is no "unless the person chooses otherwise"), so status can only be changed once the requirement exists. The API refuses a non-Draft status on create.
- Saving a new requirement opens it in the requirement screen (now with its reference, discussion and history).
- Saving an existing requirement stays on the screen and shows "Saved."; the history updates.
- Cancel returns to the requirements list without saving.
- The process is a drop-down of all processes by name, with "(none)" first.
- Change history lists, per save, who and when, then a table of Detail / Before / After. A process is shown by its name at the time of the change; no process is shown as "(none)". The record of creation says "Created the requirement."
- Discussion shows comments oldest first with author and time; the add-comment box is under them. Adding a comment does not disturb what the person is typing in the requirement form.
- Times are shown as `yyyy-MM-dd HH:mm UTC` (the app doesn't know each person's time zone).
- The form order is Reference, Title, Statement, Rationale, Priority, Status, Process. Rationale is a multi-line box under the statement, hinted "Optional: why the business needs it."
- An empty rationale is stored as no rationale and shown as "(none)" in the history, like no process. Changing it from empty to text (or back) is a change and is recorded.
- Line breaks typed in statements, rationales and comments are kept and shown.
- With no comments the discussion says "No comments yet."

### Actors and processes
- Both lists are in name order (ignoring case). The actor list shows the number of processes involving each actor; the process list shows the involved actors' names separated by commas.
- Saving an actor or process returns to its list; Cancel returns without saving.
- **Remove** asks "Remove this actor/process?" with "Yes, remove" / "No" before removing.
- If removal is refused (RULE-2, RULE-3) the message names the processes, or the requirement references, that stop it and says what to do.
- In the process screen the actors are a list of check boxes; at least one must be ticked.
- The actor screen also shows, read-only, the names of the processes that involve it.

### Working at the same time (NEED-1, NEED-2)
- **Interpretation:** "the same thing" means the same actor, process or requirement (the "things the app keeps"). Two people saving different items never conflict. Two people saving the same item conflict even if they changed different details of it.
- Adding a comment never conflicts with anything, and doesn't count as changing the requirement.
- On a conflict the save is refused, a warning says someone else changed it first, the form is refilled with what it is now, and what the person had typed is listed in the warning so they can make their change again. Removing an item that someone changed since it was opened is refused the same way.

## Technology

- .NET 10 (the current LTS; .NET 11 exists but is not LTS), C#, ASP.NET Core, Blazor Web App with interactive server rendering set globally on the router, **prerendering off** so the stored name is read before any screen renders.
- EF Core 10.0.16 with `Microsoft.EntityFrameworkCore.Sqlite`; `Microsoft.EntityFrameworkCore.Design` (private asset) only for creating migrations. No other libraries.
- Database: one file `workbook.db` in `QF_SPIKE_DATA_DIR` (default `./data`, relative to the working directory; created if missing). `Foreign Keys=True`; WAL journal mode.
- Migrations live in `Data/Migrations` and are applied by `Database.MigrateAsync()` at start-up, before the app listens.
- Port 5100 from `launchSettings.json` (profile `http`) and `Urls` in `appsettings.json`. No HTTPS.
- `IDbContextFactory<AppDb>`: one short-lived context per operation (Blazor circuits are long-lived).
- One service layer (`Services/`) holds all rules and validation; both the Blazor screens and the `/api` endpoints call it, so they behave the same.
- Requirement reference = `REQ-` + the row's integer key, created with SQLite `AUTOINCREMENT`, so numbers are never reused even if a row were ever removed. Requirements have no delete path.
- Priority and status stored as text (`Must`/`Should`/`Could`/`Wont`, `Draft`/...). "Won't" is the display and API form.
- Case-insensitive name uniqueness: a `NameKey` column (upper-invariant name) with a unique index, plus a check before saving that gives the plain-words message. Search is done in memory with culture-aware case-insensitive matching, because SQLite's `LIKE`/`lower()` only fold A–Z.
- Optimistic concurrency: integer `Version` column on actors, processes and requirements, marked as EF concurrency token and incremented on each real change. Clients send the version they started from; a mismatch, or EF's `DbUpdateConcurrencyException` in a race, yields a "stale" outcome with the current state. A save with no change does not bump the version.
- Database constraints back up the rules under races: actor→process links `RESTRICT` on the actor (RULE-2) and `CASCADE` on the process (RULE-4); requirement→process `RESTRICT` (RULE-3); comments and change records `RESTRICT` (never deleted). A constraint failure is turned back into the plain-words message by re-validating.
- Change records: a `ChangeRecords` row per save (`Created` flag for creation) with `ChangeDetails` rows (detail, before, after). Before/after are stored as display text (process by name), so history reads the same even after a process is renamed or removed.
- Times stored as UTC `DateTime`. Comments and history are ordered by insertion id, not time, so order is exact.
- API name: `X-User-Name` header or `qf_name` cookie set by `POST /api/session`. Antiforgery is disabled for `/api` (local test hook). Error shape documented in README.
- API details (documented in README): every change needs the person's name (reads don't), including actor and process changes, so the API behaves like the screens, which ask for the name first. `PUT` replaces every editable detail and must carry the `version` it started from; on update, priority and status are required. `DELETE` takes an optional `?version=`; if given, a stale version is a conflict. Requirements are addressed by reference (`REQ-3`) or number. Conflicts and refused removals are `409` with `error` `conflict` / `blocked`; refused details are `400` with a per-detail `errors` map.
- Writes go through one in-process lock (one save at a time), in addition to the version columns and database constraints, so check-then-save rules (unique names, RULE-2/3) can't race within the app.
- `builder.WebHost.UseStaticWebAssets()` is called always, so the Blazor script is served when run from source in any environment (e.g. `--no-launch-profile`), not only in Development.
- `dotnet-tools.json` (local tool manifest) pins `dotnet-ef` 10.0.16 for creating migrations; it isn't needed to run the app.
- In the UI, the name is kept in the browser with `ProtectedLocalStorage` and held per circuit in a scoped `CurrentPerson` service.
- The surrounding git repository uses an object format the SDK's source-link git reader can't read, which broke the build; `EnableSourceControlManagerQueries` and `EnableSourceLink` are set to false in the project file.
