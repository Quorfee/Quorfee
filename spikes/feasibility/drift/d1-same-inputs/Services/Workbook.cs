using Microsoft.EntityFrameworkCore;
using QfWorkbook.Data;

namespace QfWorkbook.Services;

/// <summary>
/// Every action the app offers. Used by both the screens and the HTTP API, so
/// both follow exactly the same rules.
/// </summary>
public class Workbook(IDbContextFactory<WorkbookDb> dbFactory)
{
    public const int PersonNameMax = 80;

    // All changes go through this one gate, so checks and saves never interleave.
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private const string SomeoneElseChanged =
        "Someone else changed this after you opened it. Nothing of yours was saved. " +
        "It is shown below as it is now; please make your change again.";

    // ---------------------------------------------------------------- person

    public static string? CleanPersonName(string? name)
    {
        var n = name?.Trim();
        return string.IsNullOrEmpty(n) ? null : n;
    }

    public static string? CheckPersonName(string? name)
    {
        var n = CleanPersonName(name);
        if (n == null) return "Please give your name.";
        if (n.Length > PersonNameMax) return $"Your name can be at most {PersonNameMax} characters long (it has {n.Length}).";
        return null;
    }

    // ---------------------------------------------------------------- actors

    public async Task<List<ActorView>> ListActorsAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var actors = await db.Actors.Include(a => a.Processes).AsNoTracking().ToListAsync();
        return actors.OrderBy(a => a.NameKey, StringComparer.Ordinal).Select(ToView).ToList();
    }

    public async Task<ActorView?> GetActorAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var a = await db.Actors.Include(x => x.Processes).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return a == null ? null : ToView(a);
    }

    public Task<Outcome<ActorView>> CreateActorAsync(string? person, ActorInput input) =>
        SaveActorAsync(person, null, input);

    public Task<Outcome<ActorView>> UpdateActorAsync(string? person, int id, ActorInput input) =>
        SaveActorAsync(person, id, input);

    private async Task<Outcome<ActorView>> SaveActorAsync(string? person, int? id, ActorInput input)
    {
        if (CheckPersonName(person) != null) return Outcome<ActorView>.NameRequired();
        await Gate.WaitAsync();
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync();
            Actor? actor = null;
            if (id != null)
            {
                actor = await db.Actors.FirstOrDefaultAsync(x => x.Id == id);
                if (actor == null) return Outcome<ActorView>.NotFound("This actor no longer exists. Someone may have removed it.");
            }

            var errors = new Errors();
            var name = Clean(input.Name);
            var description = CleanOptional(input.Description);
            errors.Required("name", "Name", name, 80);
            errors.MaxLength("description", "Description", description, 1000);
            if (name != null && name.Length <= 80)
            {
                var key = Key(name);
                var other = await db.Actors.AsNoTracking().FirstOrDefaultAsync(x => x.NameKey == key && x.Id != (id ?? 0));
                if (other != null) errors.Add("name", $"There is already an actor called \"{other.Name}\". Actor names must be different (ignoring upper and lower case).");
            }
            if (actor != null) CheckVersion(errors, input.Version);
            if (errors.Any) return Outcome<ActorView>.Invalid(errors.All);

            if (actor != null && input.Version != actor.Version)
                return Outcome<ActorView>.Conflict(SomeoneElseChanged, await GetActorAsync(actor.Id));

            if (actor == null)
            {
                actor = new Actor { Version = 1 };
                db.Actors.Add(actor);
            }
            else if (actor.Name == name && actor.Description == description)
            {
                return Outcome<ActorView>.Ok((await GetActorAsync(actor.Id))!);
            }
            else
            {
                actor.Version++;
            }
            actor.Name = name!;
            actor.NameKey = Key(name!);
            actor.Description = description;
            await db.SaveChangesAsync();
            return Outcome<ActorView>.Ok((await GetActorAsync(actor.Id))!);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Outcome<ActorView>.Conflict(SomeoneElseChanged, id == null ? null : await GetActorAsync(id.Value));
        }
        finally { Gate.Release(); }
    }

    public async Task<Outcome<bool>> DeleteActorAsync(string? person, int id, int? version)
    {
        if (CheckPersonName(person) != null) return Outcome<bool>.NameRequired();
        await Gate.WaitAsync();
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync();
            var actor = await db.Actors.Include(a => a.Processes).FirstOrDefaultAsync(x => x.Id == id);
            if (actor == null) return Outcome<bool>.NotFound("This actor no longer exists. Someone may have removed it.");
            if (version != null && version != actor.Version)
                return Outcome<bool>.Conflict(SomeoneElseChanged + " It was not removed.", ToView(actor));
            if (actor.Processes.Count > 0)
            {
                var names = actor.Processes.Select(p => p.Name).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
                return Outcome<bool>.InUse(
                    $"The actor \"{actor.Name}\" can't be removed because {Plural(names.Count, "process involves", "processes involve")} it: {string.Join(", ", names)}. " +
                    "Take the actor out of those processes first.", names);
            }
            db.Actors.Remove(actor);
            await db.SaveChangesAsync();
            return Outcome<bool>.Ok(true);
        }
        finally { Gate.Release(); }
    }

    private static ActorView ToView(Actor a) => new(
        a.Id, a.Name, a.Description, a.Version, a.Processes.Count,
        a.Processes.OrderBy(p => p.NameKey, StringComparer.Ordinal).Select(p => new NamedRef(p.Id, p.Name)).ToList());

    // ------------------------------------------------------------- processes

    public async Task<List<ProcessView>> ListProcessesAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var list = await db.Processes.Include(p => p.Actors).AsNoTracking().ToListAsync();
        return list.OrderBy(p => p.NameKey, StringComparer.Ordinal).Select(ToView).ToList();
    }

    public async Task<ProcessView?> GetProcessAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var p = await db.Processes.Include(x => x.Actors).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return p == null ? null : ToView(p);
    }

    public Task<Outcome<ProcessView>> CreateProcessAsync(string? person, ProcessInput input) =>
        SaveProcessAsync(person, null, input);

    public Task<Outcome<ProcessView>> UpdateProcessAsync(string? person, int id, ProcessInput input) =>
        SaveProcessAsync(person, id, input);

    private async Task<Outcome<ProcessView>> SaveProcessAsync(string? person, int? id, ProcessInput input)
    {
        if (CheckPersonName(person) != null) return Outcome<ProcessView>.NameRequired();
        await Gate.WaitAsync();
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync();
            Process? process = null;
            if (id != null)
            {
                process = await db.Processes.Include(p => p.Actors).FirstOrDefaultAsync(x => x.Id == id);
                if (process == null) return Outcome<ProcessView>.NotFound("This process no longer exists. Someone may have removed it.");
            }

            var errors = new Errors();
            var name = Clean(input.Name);
            var description = CleanOptional(input.Description);
            errors.Required("name", "Name", name, 100);
            errors.MaxLength("description", "Description", description, 2000);
            if (name != null && name.Length <= 100)
            {
                var key = Key(name);
                var other = await db.Processes.AsNoTracking().FirstOrDefaultAsync(x => x.NameKey == key && x.Id != (id ?? 0));
                if (other != null) errors.Add("name", $"There is already a process called \"{other.Name}\". Process names must be different (ignoring upper and lower case).");
            }
            var actorIds = (input.ActorIds ?? new()).Distinct().ToList();
            var actors = await db.Actors.Where(a => actorIds.Contains(a.Id)).ToListAsync();
            if (actorIds.Count == 0)
                errors.Add("actorIds", "Choose at least one actor. A process always involves at least one actor.");
            else if (actors.Count != actorIds.Count)
                errors.Add("actorIds", "One or more of the chosen actors no longer exist. Someone may have removed them; please choose again.");
            if (process != null) CheckVersion(errors, input.Version);
            if (errors.Any) return Outcome<ProcessView>.Invalid(errors.All);

            if (process != null && input.Version != process.Version)
                return Outcome<ProcessView>.Conflict(SomeoneElseChanged, await GetProcessAsync(process.Id));

            if (process == null)
            {
                process = new Process { Version = 1 };
                db.Processes.Add(process);
            }
            else
            {
                var sameActors = process.Actors.Select(a => a.Id).ToHashSet().SetEquals(actorIds);
                if (process.Name == name && process.Description == description && sameActors)
                    return Outcome<ProcessView>.Ok((await GetProcessAsync(process.Id))!);
                process.Version++;
            }
            process.Name = name!;
            process.NameKey = Key(name!);
            process.Description = description;
            process.Actors.RemoveAll(a => !actorIds.Contains(a.Id));
            foreach (var a in actors.Where(a => process.Actors.All(x => x.Id != a.Id))) process.Actors.Add(a);
            await db.SaveChangesAsync();
            return Outcome<ProcessView>.Ok((await GetProcessAsync(process.Id))!);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Outcome<ProcessView>.Conflict(SomeoneElseChanged, id == null ? null : await GetProcessAsync(id.Value));
        }
        finally { Gate.Release(); }
    }

    public async Task<Outcome<bool>> DeleteProcessAsync(string? person, int id, int? version)
    {
        if (CheckPersonName(person) != null) return Outcome<bool>.NameRequired();
        await Gate.WaitAsync();
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync();
            var process = await db.Processes.Include(p => p.Actors).FirstOrDefaultAsync(x => x.Id == id);
            if (process == null) return Outcome<bool>.NotFound("This process no longer exists. Someone may have removed it.");
            if (version != null && version != process.Version)
                return Outcome<bool>.Conflict(SomeoneElseChanged + " It was not removed.", ToView(process));
            var refs = await db.Requirements.Where(r => r.ProcessId == id).OrderBy(r => r.Number)
                .Select(r => "REQ-" + r.Number).ToListAsync();
            if (refs.Count > 0)
                return Outcome<bool>.InUse(
                    $"The process \"{process.Name}\" can't be removed because {Plural(refs.Count, "requirement belongs", "requirements belong")} to it: {string.Join(", ", refs)}. " +
                    "Move those requirements to another process, or clear their process, first.", refs);
            // RULE-4: the links to actors go with the process; the actors stay.
            db.Processes.Remove(process);
            await db.SaveChangesAsync();
            return Outcome<bool>.Ok(true);
        }
        finally { Gate.Release(); }
    }

    private static ProcessView ToView(Process p) => new(
        p.Id, p.Name, p.Description, p.Version,
        p.Actors.OrderBy(a => a.NameKey, StringComparer.Ordinal).Select(a => new NamedRef(a.Id, a.Name)).ToList());

    // ---------------------------------------------------------- requirements

    public async Task<List<RequirementSummary>> ListRequirementsAsync(string? search, string? status)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var rows = await db.Requirements.Include(r => r.Process).AsNoTracking().OrderBy(r => r.Number).ToListAsync();
        IEnumerable<Requirement> q = rows;
        var text = search?.Trim();
        if (!string.IsNullOrEmpty(text))
            q = q.Where(r => r.Title.Contains(text, StringComparison.OrdinalIgnoreCase)
                          || r.Statement.Contains(text, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(status))
        {
            var s = MatchOption(status, Statuses.All);
            q = s == null ? Enumerable.Empty<Requirement>() : q.Where(r => r.Status == s);
        }
        return q.Select(r => new RequirementSummary(r.Reference, r.Title, r.Priority, r.Status, r.ProcessId, r.Process?.Name)).ToList();
    }

    public static int? ParseReference(string? reference)
    {
        var s = reference?.Trim() ?? "";
        if (s.StartsWith("REQ-", StringComparison.OrdinalIgnoreCase)) s = s[4..];
        return int.TryParse(s, System.Globalization.NumberStyles.None, null, out var n) && n > 0 ? n : null;
    }

    public async Task<RequirementView?> GetRequirementAsync(string reference)
    {
        var number = ParseReference(reference);
        if (number == null) return null;
        await using var db = await dbFactory.CreateDbContextAsync();
        return await LoadRequirementAsync(db, number.Value);
    }

    private static async Task<RequirementView?> LoadRequirementAsync(WorkbookDb db, int number)
    {
        var r = await db.Requirements.AsNoTracking()
            .Include(x => x.Process)
            .Include(x => x.Comments)
            .Include(x => x.Changes).ThenInclude(c => c.Items)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Number == number);
        if (r == null) return null;
        return new RequirementView(
            r.Reference, r.Title, r.Statement, r.Priority, r.Status, r.ProcessId, r.Process?.Name, r.Version,
            r.Comments.OrderBy(c => c.WrittenAt).ThenBy(c => c.Id)
                .Select(c => new CommentView(c.Id, c.Text, c.Author, Utc(c.WrittenAt))).ToList(),
            r.Changes.OrderByDescending(c => c.ChangedAt).ThenByDescending(c => c.Id)
                .Select(c => new ChangeView(c.Id, c.ChangedBy, Utc(c.ChangedAt), c.Kind,
                    c.Items.OrderBy(i => i.Id).Select(i => new ChangeItemView(i.Detail, i.Before, i.After)).ToList()))
                .ToList());
    }

    public Task<Outcome<RequirementView>> CreateRequirementAsync(string? person, RequirementInput input) =>
        SaveRequirementAsync(person, null, input);

    public Task<Outcome<RequirementView>> UpdateRequirementAsync(string? person, string reference, RequirementInput input)
    {
        var number = ParseReference(reference);
        if (number == null) return Task.FromResult(Outcome<RequirementView>.NotFound($"There is no requirement {reference}."));
        return SaveRequirementAsync(person, number, input);
    }

    private async Task<Outcome<RequirementView>> SaveRequirementAsync(string? person, int? number, RequirementInput input)
    {
        if (CheckPersonName(person) != null) return Outcome<RequirementView>.NameRequired();
        var who = CleanPersonName(person)!;
        await Gate.WaitAsync();
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync();
            Requirement? req = null;
            if (number != null)
            {
                req = await db.Requirements.Include(r => r.Process).FirstOrDefaultAsync(r => r.Number == number);
                if (req == null) return Outcome<RequirementView>.NotFound($"There is no requirement REQ-{number}.");
            }

            var errors = new Errors();
            var title = Clean(input.Title);
            var statement = Clean(input.Statement);
            errors.Required("title", "Title", title, 120);
            errors.Required("statement", "Statement", statement, 4000);

            string? priority;
            if (string.IsNullOrWhiteSpace(input.Priority))
                priority = req == null ? Priorities.Should : null;
            else
                priority = MatchOption(input.Priority, Priorities.All);
            if (priority == null)
                errors.Add("priority", string.IsNullOrWhiteSpace(input.Priority)
                    ? "Priority is required. Choose Must, Should, Could or Won't."
                    : $"\"{input.Priority}\" is not a priority. Choose Must, Should, Could or Won't.");

            string? status;
            if (string.IsNullOrWhiteSpace(input.Status))
                status = req == null ? Statuses.Draft : null;
            else
                status = MatchOption(input.Status, Statuses.All);
            if (status == null)
                errors.Add("status", string.IsNullOrWhiteSpace(input.Status)
                    ? "Status is required. Choose Draft, Proposed, Accepted or Rejected."
                    : $"\"{input.Status}\" is not a status. Choose Draft, Proposed, Accepted or Rejected.");

            Process? process = null;
            if (input.ProcessId != null)
            {
                process = await db.Processes.FirstOrDefaultAsync(p => p.Id == input.ProcessId);
                if (process == null)
                    errors.Add("processId", "The chosen process doesn't exist. Someone may have removed it; please choose again.");
            }
            if (req != null) CheckVersion(errors, input.Version);
            if (errors.Any) return Outcome<RequirementView>.Invalid(errors.All);

            if (req != null && input.Version != req.Version)
                return Outcome<RequirementView>.Conflict(SomeoneElseChanged, await LoadRequirementAsync(db, req.Number));

            var now = DateTime.UtcNow;
            if (req == null)
            {
                var counter = await db.Counters.FirstOrDefaultAsync(c => c.Name == "Requirement");
                if (counter == null)
                {
                    counter = new Counter { Name = "Requirement", Value = 0 };
                    db.Counters.Add(counter);
                }
                counter.Value++;
                req = new Requirement
                {
                    Number = counter.Value, Title = title!, Statement = statement!, Priority = priority!,
                    Status = status!, ProcessId = process?.Id, Version = 1,
                };
                req.Changes.Add(new ChangeRecord { ChangedBy = who, ChangedAt = now, Kind = "Created" });
                db.Requirements.Add(req);
            }
            else
            {
                var items = new List<ChangeItem>();
                void Compare(string detail, string? before, string? after)
                {
                    if (before != after) items.Add(new ChangeItem { Detail = detail, Before = before, After = after });
                }
                Compare("Title", req.Title, title);
                Compare("Statement", req.Statement, statement);
                Compare("Priority", req.Priority, priority);
                Compare("Status", req.Status, status);
                if (req.ProcessId != process?.Id)
                    items.Add(new ChangeItem { Detail = "Process", Before = req.Process?.Name, After = process?.Name });

                // RULE-5: saving with nothing changed adds no change record.
                if (items.Count == 0) return Outcome<RequirementView>.Ok((await LoadRequirementAsync(db, req.Number))!);

                req.Title = title!;
                req.Statement = statement!;
                req.Priority = priority!;
                req.Status = status!;
                req.ProcessId = process?.Id;
                req.Process = process;
                req.Version++;
                req.Changes.Add(new ChangeRecord { ChangedBy = who, ChangedAt = now, Kind = "Changed", Items = items });
            }
            await db.SaveChangesAsync();
            return Outcome<RequirementView>.Ok((await LoadRequirementAsync(db, req.Number))!);
        }
        catch (DbUpdateConcurrencyException)
        {
            await using var db2 = await dbFactory.CreateDbContextAsync();
            return Outcome<RequirementView>.Conflict(SomeoneElseChanged, number == null ? null : await LoadRequirementAsync(db2, number.Value));
        }
        finally { Gate.Release(); }
    }

    public async Task<Outcome<CommentView>> AddCommentAsync(string? person, string reference, CommentInput input)
    {
        if (CheckPersonName(person) != null) return Outcome<CommentView>.NameRequired();
        var number = ParseReference(reference);
        if (number == null) return Outcome<CommentView>.NotFound($"There is no requirement {reference}.");
        await Gate.WaitAsync();
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync();
            var req = await db.Requirements.FirstOrDefaultAsync(r => r.Number == number);
            if (req == null) return Outcome<CommentView>.NotFound($"There is no requirement REQ-{number}.");
            var errors = new Errors();
            var text = Clean(input.Text);
            errors.Required("text", "Comment", text, 2000);
            if (errors.Any) return Outcome<CommentView>.Invalid(errors.All);
            // RULE-6: a comment adds no change record and doesn't change the requirement's version.
            var c = new Comment { RequirementId = req.Id, Text = text!, Author = CleanPersonName(person)!, WrittenAt = DateTime.UtcNow };
            db.Comments.Add(c);
            await db.SaveChangesAsync();
            return Outcome<CommentView>.Ok(new CommentView(c.Id, c.Text, c.Author, Utc(c.WrittenAt)));
        }
        finally { Gate.Release(); }
    }

    // --------------------------------------------------------------- helpers

    private static string? Clean(string? s)
    {
        var t = s?.Trim();
        return string.IsNullOrEmpty(t) ? null : t;
    }

    private static string? CleanOptional(string? s) => Clean(s);

    private static string Key(string name) => name.ToUpperInvariant();

    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);

    private static string? MatchOption(string? value, string[] options)
    {
        var v = value?.Trim();
        if (string.IsNullOrEmpty(v)) return null;
        var hit = options.FirstOrDefault(o => string.Equals(o, v, StringComparison.OrdinalIgnoreCase));
        // Accept "Wont" (without the apostrophe) or a typographic apostrophe for "Won't".
        if (hit == null && v.Replace("’", "'").Replace("'", "").Equals("Wont", StringComparison.OrdinalIgnoreCase)
            && options.Contains(Priorities.Wont)) hit = Priorities.Wont;
        return hit;
    }

    private static void CheckVersion(Errors errors, int? version)
    {
        if (version == null)
            errors.Add("version", "The version you are changing is missing. Open the item again and repeat your change.");
    }

    private static string Plural(int n, string one, string many) => n == 1 ? "this " + one : $"these {n} " + many;

    private sealed class Errors
    {
        public Dictionary<string, List<string>> All { get; } = new();
        public bool Any => All.Count > 0;

        public void Add(string key, string message)
        {
            if (!All.TryGetValue(key, out var list)) All[key] = list = new();
            list.Add(message);
        }

        public void Required(string key, string label, string? value, int max)
        {
            if (value == null) Add(key, $"{label} is required.");
            else MaxLength(key, label, value, max);
        }

        public void MaxLength(string key, string label, string? value, int max)
        {
            if (value != null && value.Length > max)
                Add(key, $"{label} can be at most {max} characters long (it has {value.Length}).");
        }
    }
}
