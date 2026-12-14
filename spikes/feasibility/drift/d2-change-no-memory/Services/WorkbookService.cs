using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Workbook.Data;

namespace Workbook.Services;

/// <summary>
/// Every action of the app. Both the screens and the HTTP API call this, so they behave the same.
/// All saves run one at a time (a single write lock), which makes the checks for unique names,
/// "still in use" and "someone else changed it first" exact.
/// </summary>
public class WorkbookService(IDbContextFactory<WorkbookDb> dbFactory)
{
    public const int ActorNameMax = 80, ActorDescriptionMax = 1000;
    public const int ProcessNameMax = 100, ProcessDescriptionMax = 2000;
    public const int TitleMax = 100, StatementMax = 4000, RationaleMax = 1000;
    public const int CommentMax = 2000, PersonNameMax = 100;

    private readonly SemaphoreSlim _writeLock = new(1, 1);

    // ------------------------------------------------------------------ people

    public async Task<Result<SessionView>> StartSessionAsync(SessionInput input)
    {
        var errors = new Dictionary<string, string>();
        var name = Text(input.Name, "name", "Your name", PersonNameMax, true, errors);
        if (errors.Count > 0) return Result<SessionView>.Invalid(errors);
        await using var db = await dbFactory.CreateDbContextAsync();
        var session = new UserSession { Id = Guid.NewGuid(), Name = name!, StartedAt = DateTime.UtcNow };
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        return Result<SessionView>.Success(new SessionView(session.Id, session.Name));
    }

    public async Task<SessionView?> GetSessionAsync(Guid id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var s = await db.Sessions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return s is null ? null : new SessionView(s.Id, s.Name);
    }

    // ------------------------------------------------------------------ actors

    public async Task<List<ActorRow>> ListActorsAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var rows = await db.Actors.AsNoTracking()
            .Select(a => new ActorRow(a.Id, a.Name, a.Description, a.Processes.Count, a.Version))
            .ToListAsync();
        return rows.OrderBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public async Task<ActorView?> GetActorAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await LoadActorView(db, id);
    }

    private static async Task<ActorView?> LoadActorView(WorkbookDb db, int id)
    {
        var a = await db.Actors.AsNoTracking().Include(x => x.Processes).FirstOrDefaultAsync(x => x.Id == id);
        if (a is null) return null;
        return new ActorView(a.Id, a.Name, a.Description, a.Version,
            a.Processes.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).Select(p => new NamedRef(p.Id, p.Name)).ToList());
    }

    public Task<Result<ActorView>> CreateActorAsync(ActorInput input) => SaveActorAsync(null, input);
    public Task<Result<ActorView>> UpdateActorAsync(int id, ActorInput input) => SaveActorAsync(id, input);

    private async Task<Result<ActorView>> SaveActorAsync(int? id, ActorInput input)
    {
        await _writeLock.WaitAsync();
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync();
            Actor? actor = null;
            if (id is int existingId)
            {
                actor = await db.Actors.FirstOrDefaultAsync(x => x.Id == existingId);
                if (actor is null) return Result<ActorView>.NotFound(GoneMessage("actor"));
                if (input.Version is null)
                    return Result<ActorView>.Invalid(new() { ["version"] = VersionMissing });
                if (input.Version != actor.Version)
                    return Result<ActorView>.Stale(StaleMessage("actor"), (await LoadActorView(db, actor.Id))!);
            }

            var errors = new Dictionary<string, string>();
            var name = Text(input.Name, "name", "Name", ActorNameMax, true, errors);
            var description = Text(input.Description, "description", "Description", ActorDescriptionMax, false, errors);
            if (name is not null)
            {
                var key = Key(name);
                if (await db.Actors.AnyAsync(x => x.NameKey == key && x.Id != (id ?? 0)))
                    errors["name"] = $"Name: there is already an actor called \"{name}\" (names are compared ignoring upper and lower case).";
            }
            if (errors.Count > 0) return Result<ActorView>.Invalid(errors);

            if (actor is null)
            {
                actor = new Actor();
                db.Actors.Add(actor);
            }
            else if (actor.Name == name && actor.Description == description)
            {
                return Result<ActorView>.Success((await LoadActorView(db, actor.Id))!);
            }
            else actor.Version++;

            actor.Name = name!;
            actor.NameKey = Key(name!);
            actor.Description = description;
            await db.SaveChangesAsync();
            return Result<ActorView>.Success((await LoadActorView(db, actor.Id))!);
        }
        finally { _writeLock.Release(); }
    }

    public async Task<Result<bool>> DeleteActorAsync(int id, int? version)
    {
        await _writeLock.WaitAsync();
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync();
            var actor = await db.Actors.Include(a => a.Processes).FirstOrDefaultAsync(x => x.Id == id);
            if (actor is null) return Result<bool>.NotFound(GoneMessage("actor"));
            if (version is not null && version != actor.Version)
                return Result<bool>.Stale(StaleMessage("actor"), (await LoadActorView(db, id))!);
            if (actor.Processes.Count > 0)
            {
                var names = actor.Processes.Select(p => p.Name).OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList();
                return Result<bool>.InUse(
                    $"The actor \"{actor.Name}\" can't be removed because {(names.Count == 1 ? "this process involves" : "these processes involve")} it: "
                    + string.Join(", ", names.Select(n => $"\"{n}\"")) + ".", names);
            }
            db.Actors.Remove(actor);
            await db.SaveChangesAsync();
            return Result<bool>.Success(true);
        }
        finally { _writeLock.Release(); }
    }

    // ------------------------------------------------------------------ processes

    public async Task<List<ProcessView>> ListProcessesAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var all = await db.Processes.AsNoTracking().Include(p => p.Actors).ToListAsync();
        return all.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(p => ToView(p, [])).ToList();
    }

    public async Task<ProcessView?> GetProcessAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await LoadProcessView(db, id);
    }

    private static ProcessView ToView(Process p, List<string> requirements) =>
        new(p.Id, p.Name, p.Description, p.Version,
            p.Actors.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).Select(a => new NamedRef(a.Id, a.Name)).ToList(),
            requirements);

    private static async Task<ProcessView?> LoadProcessView(WorkbookDb db, int id)
    {
        var p = await db.Processes.AsNoTracking().Include(x => x.Actors).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return null;
        var reqs = await db.Requirements.AsNoTracking().Where(r => r.ProcessId == id).OrderBy(r => r.Id).Select(r => r.Id).ToListAsync();
        return ToView(p, reqs.Select(Labels.Reference).ToList());
    }

    public Task<Result<ProcessView>> CreateProcessAsync(ProcessInput input) => SaveProcessAsync(null, input);
    public Task<Result<ProcessView>> UpdateProcessAsync(int id, ProcessInput input) => SaveProcessAsync(id, input);

    private async Task<Result<ProcessView>> SaveProcessAsync(int? id, ProcessInput input)
    {
        await _writeLock.WaitAsync();
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync();
            Process? process = null;
            if (id is int existingId)
            {
                process = await db.Processes.Include(p => p.Actors).FirstOrDefaultAsync(x => x.Id == existingId);
                if (process is null) return Result<ProcessView>.NotFound(GoneMessage("process"));
                if (input.Version is null)
                    return Result<ProcessView>.Invalid(new() { ["version"] = VersionMissing });
                if (input.Version != process.Version)
                    return Result<ProcessView>.Stale(StaleMessage("process"), (await LoadProcessView(db, process.Id))!);
            }

            var errors = new Dictionary<string, string>();
            var name = Text(input.Name, "name", "Name", ProcessNameMax, true, errors);
            var description = Text(input.Description, "description", "Description", ProcessDescriptionMax, false, errors);
            if (name is not null)
            {
                var key = Key(name);
                if (await db.Processes.AnyAsync(x => x.NameKey == key && x.Id != (id ?? 0)))
                    errors["name"] = $"Name: there is already a process called \"{name}\" (names are compared ignoring upper and lower case).";
            }
            var actorIds = (input.ActorIds ?? []).Distinct().ToList();
            var actors = await db.Actors.Where(a => actorIds.Contains(a.Id)).ToListAsync();
            if (actorIds.Count == 0)
                errors["actorIds"] = "Actors involved: choose at least one actor. A process always involves at least one actor.";
            else if (actors.Count != actorIds.Count)
            {
                var missing = actorIds.Except(actors.Select(a => a.Id)).Select(i => i.ToString(CultureInfo.InvariantCulture));
                errors["actorIds"] = "Actors involved: " + (actorIds.Count - actors.Count == 1 ? "one of the chosen actors no longer exists" : "some of the chosen actors no longer exist")
                    + $" (id {string.Join(", ", missing)}). Choose from the existing actors.";
            }
            if (errors.Count > 0) return Result<ProcessView>.Invalid(errors);

            if (process is null)
            {
                process = new Process();
                db.Processes.Add(process);
            }
            else
            {
                var same = process.Name == name && process.Description == description
                    && process.Actors.Select(a => a.Id).ToHashSet().SetEquals(actorIds);
                if (same) return Result<ProcessView>.Success((await LoadProcessView(db, process.Id))!);
                process.Version++;
            }
            process.Name = name!;
            process.NameKey = Key(name!);
            process.Description = description;
            process.Actors.RemoveAll(a => !actorIds.Contains(a.Id));
            foreach (var a in actors.Where(a => process.Actors.All(x => x.Id != a.Id))) process.Actors.Add(a);
            await db.SaveChangesAsync();
            return Result<ProcessView>.Success((await LoadProcessView(db, process.Id))!);
        }
        finally { _writeLock.Release(); }
    }

    public async Task<Result<bool>> DeleteProcessAsync(int id, int? version)
    {
        await _writeLock.WaitAsync();
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync();
            var process = await db.Processes.Include(p => p.Actors).FirstOrDefaultAsync(x => x.Id == id);
            if (process is null) return Result<bool>.NotFound(GoneMessage("process"));
            if (version is not null && version != process.Version)
                return Result<bool>.Stale(StaleMessage("process"), (await LoadProcessView(db, id))!);
            var reqs = await db.Requirements.Where(r => r.ProcessId == id).OrderBy(r => r.Id).Select(r => new { r.Id, r.Title }).ToListAsync();
            if (reqs.Count > 0)
            {
                var refs = reqs.Select(r => Labels.Reference(r.Id)).ToList();
                return Result<bool>.InUse(
                    $"The process \"{process.Name}\" can't be removed because {(reqs.Count == 1 ? "this requirement belongs" : "these requirements belong")} to it: "
                    + string.Join(", ", reqs.Select(r => $"{Labels.Reference(r.Id)} \"{r.Title}\"")) + ".", refs);
            }
            // RULE-4: removing the process removes which actors it involved (the links), never the actors.
            process.Actors.Clear();
            db.Processes.Remove(process);
            await db.SaveChangesAsync();
            return Result<bool>.Success(true);
        }
        finally { _writeLock.Release(); }
    }

    // ------------------------------------------------------------------ requirements

    public async Task<Result<List<RequirementRow>>> ListRequirementsAsync(string? search, string? status)
    {
        RequirementStatus? only = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Labels.TryParseStatus(status, out var s))
                return Result<List<RequirementRow>>.Invalid(new() { ["status"] = $"Status: \"{status}\" is not a status. Choose one of {string.Join(", ", Labels.Statuses)}." });
            only = s;
        }
        await using var db = await dbFactory.CreateDbContextAsync();
        var q = db.Requirements.AsNoTracking().Include(r => r.Process).AsQueryable();
        if (only is not null) q = q.Where(r => r.Status == only);
        var list = await q.OrderBy(r => r.Id).ToListAsync();
        var term = search?.Trim();
        if (!string.IsNullOrEmpty(term))
            list = list.Where(r => r.Title.Contains(term, StringComparison.CurrentCultureIgnoreCase)
                                || r.Statement.Contains(term, StringComparison.CurrentCultureIgnoreCase)).ToList();
        return Result<List<RequirementRow>>.Success(list.Select(r => new RequirementRow(
            r.Id, Labels.Reference(r.Id), r.Title, Labels.Of(r.Priority), Labels.Of(r.Status), r.ProcessId, r.Process?.Name, r.Version)).ToList());
    }

    public async Task<RequirementView?> GetRequirementAsync(int number)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await LoadRequirementView(db, number);
    }

    private static async Task<RequirementView?> LoadRequirementView(WorkbookDb db, int number)
    {
        var r = await db.Requirements.AsNoTracking().Include(x => x.Process).FirstOrDefaultAsync(x => x.Id == number);
        if (r is null) return null;
        var comments = await db.Comments.AsNoTracking().Where(c => c.RequirementId == number)
            .OrderBy(c => c.WrittenAt).ThenBy(c => c.Id).ToListAsync();
        var changes = await db.ChangeRecords.AsNoTracking().Include(c => c.Details).Where(c => c.RequirementId == number)
            .OrderByDescending(c => c.ChangedAt).ThenByDescending(c => c.Id).ToListAsync();
        return new RequirementView(r.Id, Labels.Reference(r.Id), r.Title, r.Statement, r.Rationale,
            Labels.Of(r.Priority), Labels.Of(r.Status), r.ProcessId, r.Process?.Name, r.Version,
            comments.Select(c => new CommentView(c.Id, c.Text, c.Author, c.WrittenAt)).ToList(),
            changes.Select(c => new ChangeRecordView(c.Id, c.ChangedBy, c.ChangedAt, c.IsCreation,
                c.Details.OrderBy(d => d.Position).Select(d => new ChangeDetailView(d.Detail, d.Before, d.After)).ToList())).ToList());
    }

    public Task<Result<RequirementView>> CreateRequirementAsync(RequirementInput input, string author) =>
        SaveRequirementAsync(null, input, author);

    public Task<Result<RequirementView>> UpdateRequirementAsync(int number, RequirementInput input, string author) =>
        SaveRequirementAsync(number, input, author);

    private async Task<Result<RequirementView>> SaveRequirementAsync(int? number, RequirementInput input, string author)
    {
        if (string.IsNullOrWhiteSpace(author)) return Result<RequirementView>.NoName();
        await _writeLock.WaitAsync();
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync();
            Requirement? req = null;
            if (number is int n)
            {
                req = await db.Requirements.Include(r => r.Process).FirstOrDefaultAsync(r => r.Id == n);
                if (req is null) return Result<RequirementView>.NotFound($"There is no requirement {Labels.Reference(n)}.");
                if (input.Version is null)
                    return Result<RequirementView>.Invalid(new() { ["version"] = VersionMissing });
                if (input.Version != req.Version)
                    return Result<RequirementView>.Stale(
                        $"Someone else changed {Labels.Reference(n)} after you opened it, so your changes were not saved. "
                        + "Here is how it is now; please make your change again.",
                        (await LoadRequirementView(db, n))!);
            }

            var errors = new Dictionary<string, string>();
            var title = Text(input.Title, "title", "Title", TitleMax, true, errors);
            var statement = Text(input.Statement, "statement", "Statement", StatementMax, true, errors);
            var rationale = Text(input.Rationale, "rationale", "Rationale", RationaleMax, false, errors);

            var priority = Priority.Should;
            if (input.Priority is null && req is null) priority = Priority.Should; // default for a new requirement
            else if (input.Priority is null) errors["priority"] = $"Priority: choose one of {string.Join(", ", Labels.Priorities)}.";
            else if (!Labels.TryParsePriority(input.Priority, out priority))
                errors["priority"] = $"Priority: \"{input.Priority}\" is not a priority. Choose one of {string.Join(", ", Labels.Priorities)}.";

            var status = RequirementStatus.Draft;
            if (req is null)
            {
                if (input.Status is not null && !(Labels.TryParseStatus(input.Status, out var s0) && s0 == RequirementStatus.Draft))
                    errors["status"] = "Status: a new requirement always starts as Draft. Save it first, then change its status.";
            }
            else if (input.Status is null) errors["status"] = $"Status: choose one of {string.Join(", ", Labels.Statuses)}.";
            else if (!Labels.TryParseStatus(input.Status, out status))
                errors["status"] = $"Status: \"{input.Status}\" is not a status. Choose one of {string.Join(", ", Labels.Statuses)}.";

            Process? process = null;
            if (input.ProcessId is int pid)
            {
                process = await db.Processes.FirstOrDefaultAsync(p => p.Id == pid);
                if (process is null) errors["processId"] = "Process: the chosen process no longer exists. Choose another process or leave it blank.";
            }
            if (errors.Count > 0) return Result<RequirementView>.Invalid(errors);

            var now = DateTime.UtcNow;
            if (req is null)
            {
                req = new Requirement
                {
                    Title = title!, Statement = statement!, Rationale = rationale, Priority = priority,
                    Status = RequirementStatus.Draft, ProcessId = process?.Id, Version = 1
                };
                req.Changes.Add(new ChangeRecord { ChangedBy = author, ChangedAt = now, IsCreation = true });
                db.Requirements.Add(req);
                await db.SaveChangesAsync();
                return Result<RequirementView>.Success((await LoadRequirementView(db, req.Id))!);
            }

            var details = new List<ChangeDetail>();
            void Track(string detail, string? before, string? after)
            {
                if (before != after) details.Add(new ChangeDetail { Position = details.Count, Detail = detail, Before = before, After = after });
            }
            Track("Title", req.Title, title);
            Track("Statement", req.Statement, statement);
            Track("Rationale", req.Rationale, rationale);
            Track("Priority", Labels.Of(req.Priority), Labels.Of(priority));
            Track("Status", Labels.Of(req.Status), Labels.Of(status));
            if (req.ProcessId != process?.Id)
                details.Add(new ChangeDetail { Position = details.Count, Detail = "Process", Before = req.Process?.Name, After = process?.Name });

            if (details.Count == 0) return Result<RequirementView>.Success((await LoadRequirementView(db, req.Id))!);

            req.Title = title!;
            req.Statement = statement!;
            req.Rationale = rationale;
            req.Priority = priority;
            req.Status = status;
            req.ProcessId = process?.Id;
            req.Process = process;
            req.Version++;
            db.ChangeRecords.Add(new ChangeRecord { RequirementId = req.Id, ChangedBy = author, ChangedAt = now, Details = details });
            await db.SaveChangesAsync();
            return Result<RequirementView>.Success((await LoadRequirementView(db, req.Id))!);
        }
        finally { _writeLock.Release(); }
    }

    public async Task<Result<CommentView>> AddCommentAsync(int number, CommentInput input, string author)
    {
        if (string.IsNullOrWhiteSpace(author)) return Result<CommentView>.NoName();
        var errors = new Dictionary<string, string>();
        var text = Text(input.Text, "text", "Comment", CommentMax, true, errors);
        await _writeLock.WaitAsync();
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync();
            if (!await db.Requirements.AnyAsync(r => r.Id == number))
                return Result<CommentView>.NotFound($"There is no requirement {Labels.Reference(number)}.");
            if (errors.Count > 0) return Result<CommentView>.Invalid(errors);
            var c = new Comment { RequirementId = number, Text = text!, Author = author, WrittenAt = DateTime.UtcNow };
            db.Comments.Add(c);
            await db.SaveChangesAsync();
            return Result<CommentView>.Success(new CommentView(c.Id, c.Text, c.Author, c.WrittenAt));
        }
        finally { _writeLock.Release(); }
    }

    // ------------------------------------------------------------------ helpers

    private const string VersionMissing =
        "Version: say which version you are changing (the \"version\" you were given when you read it), so the app can tell whether someone else changed it first.";

    private static string GoneMessage(string what) => $"This {what} doesn't exist. Someone else may have removed it.";

    private static string StaleMessage(string what) =>
        $"Someone else changed this {what} after you opened it, so your change was not saved. Here is how it is now; please make your change again.";

    private static string Key(string name) => name.ToUpperInvariant();

    /// <summary>Trims the text; blank counts as missing. Checks required and length (counted in characters as people see them).</summary>
    private static string? Text(string? value, string key, string label, int max, bool required, Dictionary<string, string> errors)
    {
        var t = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (t is null)
        {
            if (required) errors[key] = $"{label} is required.";
            return null;
        }
        var length = new StringInfo(t).LengthInTextElements;
        if (length > max) errors[key] = $"{label} is too long: it can be at most {max} characters, and it has {length}.";
        return t;
    }
}
