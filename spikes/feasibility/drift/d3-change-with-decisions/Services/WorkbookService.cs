using Microsoft.EntityFrameworkCore;
using Workbook.Data;

namespace Workbook.Services;

/// <summary>All rules and validation. The screens and the /api endpoints both call this.</summary>
public class WorkbookService(IDbContextFactory<AppDb> dbs)
{
    // Writes are done one at a time within the app; the database constraints and
    // version columns back this up.
    private static readonly SemaphoreSlim WriteLock = new(1, 1);

    private static string StaleMessage(string thing) =>
        $"Someone else changed this {thing} first, so your change was not saved. It is shown as it is now; please make your change again.";

    // ---------------------------------------------------------------- actors

    public async Task<List<ActorView>> ListActorsAsync()
    {
        await using var db = await dbs.CreateDbContextAsync();
        var actors = await db.Actors.AsNoTracking()
            .Include(a => a.Processes).ThenInclude(pa => pa.Process)
            .ToListAsync();
        return actors.OrderBy(a => a.NameKey, StringComparer.Ordinal).ThenBy(a => a.Id).Select(ToView).ToList();
    }

    public async Task<ActorView?> GetActorAsync(int id)
    {
        await using var db = await dbs.CreateDbContextAsync();
        var a = await db.Actors.AsNoTracking().Include(x => x.Processes).ThenInclude(pa => pa.Process)
            .FirstOrDefaultAsync(x => x.Id == id);
        return a is null ? null : ToView(a);
    }

    private static ActorView ToView(Actor a) => new(a.Id, a.Name, a.Description, a.Processes.Count,
        a.Processes.Select(pa => new NamedRef(pa.Process.Id, pa.Process.Name))
            .OrderBy(p => p.Name.ToUpperInvariant(), StringComparer.Ordinal).ToList(), a.Version);

    private static async Task<(string? name, string? desc, Dictionary<string, string> errors)> CheckActorAsync(AppDb db, ActorInput input, int? selfId)
    {
        var errors = new Dictionary<string, string>();
        var name = Text.Clean(input.Name);
        var desc = Text.Clean(input.Description);
        Text.Required(errors, "name", "Name", name, 80);
        Text.MaxLength(errors, "description", "Description", desc, 1000);
        if (name is not null && !errors.ContainsKey("name"))
        {
            var key = Text.Key(name);
            var clash = await db.Actors.AsNoTracking().FirstOrDefaultAsync(a => a.NameKey == key && a.Id != (selfId ?? 0));
            if (clash is not null) errors["name"] = $"There is already an actor called \"{clash.Name}\". Names must differ by more than upper and lower case.";
        }
        return (name, desc, errors);
    }

    public Task<Outcome<ActorView>> CreateActorAsync(ActorInput input) => Write(async db =>
    {
        var (name, desc, errors) = await CheckActorAsync(db, input, null);
        if (errors.Count > 0) return Outcome<ActorView>.Invalid(errors);
        var a = new Actor { Name = name!, NameKey = Text.Key(name!), Description = desc };
        db.Actors.Add(a);
        await db.SaveChangesAsync();
        return Outcome<ActorView>.Ok((await GetActorAsync(a.Id))!);
    });

    public Task<Outcome<ActorView>> UpdateActorAsync(int id, ActorInput input) => Write(async db =>
    {
        var a = await db.Actors.FirstOrDefaultAsync(x => x.Id == id);
        if (a is null) return Outcome<ActorView>.NotFound($"There is no actor with id {id}. Someone may have removed it.");
        if (input.Version is null) return Outcome<ActorView>.Invalid(new() { ["version"] = "Version is required: send the version you started from." });
        if (input.Version != a.Version) return Outcome<ActorView>.Stale(await GetActorAsync(id), StaleMessage("actor"));
        var (name, desc, errors) = await CheckActorAsync(db, input, id);
        if (errors.Count > 0) return Outcome<ActorView>.Invalid(errors);
        if (a.Name != name || a.Description != desc)
        {
            a.Name = name!; a.NameKey = Text.Key(name!); a.Description = desc; a.Version++;
            await db.SaveChangesAsync();
        }
        return Outcome<ActorView>.Ok((await GetActorAsync(id))!);
    }, () => GetActorAsync(id), "actor");

    public Task<Outcome<ActorView>> RemoveActorAsync(int id, int? version) => Write(async db =>
    {
        var a = await db.Actors.Include(x => x.Processes).ThenInclude(pa => pa.Process).FirstOrDefaultAsync(x => x.Id == id);
        if (a is null) return Outcome<ActorView>.NotFound($"There is no actor with id {id}. Someone may have removed it already.");
        var view = ToView(a);
        if (version is not null && version != a.Version) return Outcome<ActorView>.Stale(view, StaleMessage("actor"));
        if (a.Processes.Count > 0)
        {
            var names = view.Processes.Select(p => p.Name).ToList();
            return Outcome<ActorView>.Blocked(
                $"\"{a.Name}\" can't be removed because these processes involve it: {string.Join(", ", names.Select(n => $"\"{n}\""))}. " +
                "Take it out of those processes (or remove them) first.", names);
        }
        db.Actors.Remove(a);
        await db.SaveChangesAsync();
        return Outcome<ActorView>.Ok(view);
    }, () => GetActorAsync(id), "actor");

    // ------------------------------------------------------------- processes

    public async Task<List<ProcessView>> ListProcessesAsync()
    {
        await using var db = await dbs.CreateDbContextAsync();
        var list = await db.Processes.AsNoTracking().Include(p => p.Actors).ThenInclude(pa => pa.Actor).ToListAsync();
        var counts = await db.Requirements.Where(r => r.ProcessId != null).GroupBy(r => r.ProcessId!.Value)
            .Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        return list.OrderBy(p => p.NameKey, StringComparer.Ordinal).ThenBy(p => p.Id)
            .Select(p => ToView(p, counts.GetValueOrDefault(p.Id))).ToList();
    }

    public async Task<ProcessView?> GetProcessAsync(int id)
    {
        await using var db = await dbs.CreateDbContextAsync();
        var p = await db.Processes.AsNoTracking().Include(x => x.Actors).ThenInclude(pa => pa.Actor).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return null;
        var n = await db.Requirements.CountAsync(r => r.ProcessId == id);
        return ToView(p, n);
    }

    private static ProcessView ToView(Process p, int reqCount) => new(p.Id, p.Name, p.Description,
        p.Actors.Select(pa => new NamedRef(pa.Actor.Id, pa.Actor.Name))
            .OrderBy(a => a.Name.ToUpperInvariant(), StringComparer.Ordinal).ToList(), reqCount, p.Version);

    private static async Task<(string? name, string? desc, List<int> actorIds, Dictionary<string, string> errors)> CheckProcessAsync(AppDb db, ProcessInput input, int? selfId)
    {
        var errors = new Dictionary<string, string>();
        var name = Text.Clean(input.Name);
        var desc = Text.Clean(input.Description);
        Text.Required(errors, "name", "Name", name, 100);
        Text.MaxLength(errors, "description", "Description", desc, 2000);
        if (name is not null && !errors.ContainsKey("name"))
        {
            var key = Text.Key(name);
            var clash = await db.Processes.AsNoTracking().FirstOrDefaultAsync(p => p.NameKey == key && p.Id != (selfId ?? 0));
            if (clash is not null) errors["name"] = $"There is already a process called \"{clash.Name}\". Names must differ by more than upper and lower case.";
        }
        var ids = (input.ActorIds ?? new()).Distinct().ToList();
        if (ids.Count == 0) errors["actorIds"] = "Choose at least one actor involved in this process.";
        else
        {
            var known = await db.Actors.Where(a => ids.Contains(a.Id)).Select(a => a.Id).ToListAsync();
            var missing = ids.Except(known).ToList();
            if (missing.Count > 0) errors["actorIds"] = $"Some chosen actors no longer exist (id {string.Join(", ", missing)}). Someone may have removed them; choose again.";
        }
        return (name, desc, ids, errors);
    }

    public Task<Outcome<ProcessView>> CreateProcessAsync(ProcessInput input) => Write(async db =>
    {
        var (name, desc, ids, errors) = await CheckProcessAsync(db, input, null);
        if (errors.Count > 0) return Outcome<ProcessView>.Invalid(errors);
        var p = new Process { Name = name!, NameKey = Text.Key(name!), Description = desc };
        foreach (var id in ids) p.Actors.Add(new ProcessActor { ActorId = id });
        db.Processes.Add(p);
        await db.SaveChangesAsync();
        return Outcome<ProcessView>.Ok((await GetProcessAsync(p.Id))!);
    });

    public Task<Outcome<ProcessView>> UpdateProcessAsync(int id, ProcessInput input) => Write(async db =>
    {
        var p = await db.Processes.Include(x => x.Actors).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return Outcome<ProcessView>.NotFound($"There is no process with id {id}. Someone may have removed it.");
        if (input.Version is null) return Outcome<ProcessView>.Invalid(new() { ["version"] = "Version is required: send the version you started from." });
        if (input.Version != p.Version) return Outcome<ProcessView>.Stale(await GetProcessAsync(id), StaleMessage("process"));
        var (name, desc, ids, errors) = await CheckProcessAsync(db, input, id);
        if (errors.Count > 0) return Outcome<ProcessView>.Invalid(errors);
        var oldIds = p.Actors.Select(x => x.ActorId).ToHashSet();
        var changed = p.Name != name || p.Description != desc || !oldIds.SetEquals(ids);
        if (changed)
        {
            p.Name = name!; p.NameKey = Text.Key(name!); p.Description = desc;
            p.Actors.RemoveAll(x => !ids.Contains(x.ActorId));
            foreach (var aid in ids.Where(i => !oldIds.Contains(i))) p.Actors.Add(new ProcessActor { ActorId = aid });
            p.Version++;
            await db.SaveChangesAsync();
        }
        return Outcome<ProcessView>.Ok((await GetProcessAsync(id))!);
    }, () => GetProcessAsync(id), "process");

    public Task<Outcome<ProcessView>> RemoveProcessAsync(int id, int? version) => Write(async db =>
    {
        var p = await db.Processes.Include(x => x.Actors).ThenInclude(pa => pa.Actor).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return Outcome<ProcessView>.NotFound($"There is no process with id {id}. Someone may have removed it already.");
        var reqIds = await db.Requirements.Where(r => r.ProcessId == id).OrderBy(r => r.Id).Select(r => r.Id).ToListAsync();
        var view = ToView(p, reqIds.Count);
        if (version is not null && version != p.Version) return Outcome<ProcessView>.Stale(view, StaleMessage("process"));
        if (reqIds.Count > 0)
        {
            var refs = reqIds.Select(References.Of).ToList();
            return Outcome<ProcessView>.Blocked(
                $"\"{p.Name}\" can't be removed because these requirements belong to it: {string.Join(", ", refs)}. " +
                "Move them to another process (or to no process) first.", refs);
        }
        db.Processes.Remove(p); // RULE-4: its actor links go with it (cascade); the actors stay.
        await db.SaveChangesAsync();
        return Outcome<ProcessView>.Ok(view);
    }, () => GetProcessAsync(id), "process");

    // ---------------------------------------------------------- requirements

    public async Task<List<RequirementSummary>> ListRequirementsAsync(string? search = null, string? status = null)
    {
        await using var db = await dbs.CreateDbContextAsync();
        var q = db.Requirements.AsNoTracking().Include(r => r.Process).AsQueryable();
        var st = Statuses.Parse(status);
        if (st is not null) q = q.Where(r => r.Status == st);
        var list = await q.OrderBy(r => r.Id).ToListAsync();
        var s = Text.Clean(search);
        if (s is not null) list = list.Where(r => Text.Contains(r.Title, s) || Text.Contains(r.Statement, s)).ToList();
        return list.Select(r => new RequirementSummary(References.Of(r.Id), r.Id, r.Title, Priorities.ToDisplay(r.Priority),
            r.Status, r.ProcessId, r.Process?.Name)).ToList();
    }

    public async Task<RequirementView?> GetRequirementAsync(int number)
    {
        await using var db = await dbs.CreateDbContextAsync();
        var r = await db.Requirements.AsNoTracking().Include(x => x.Process).FirstOrDefaultAsync(x => x.Id == number);
        return r is null ? null : ToView(r);
    }

    private static RequirementView ToView(Requirement r) => new(References.Of(r.Id), r.Id, r.Title, r.Statement, r.Rationale,
        Priorities.ToDisplay(r.Priority), r.Status, r.ProcessId, r.Process?.Name, r.Version);

    private record CheckedRequirement(string? Title, string? Statement, string? Rationale, string? Priority, string? Status, Process? Process);

    private static async Task<(CheckedRequirement value, Dictionary<string, string> errors)> CheckRequirementAsync(AppDb db, RequirementInput input, bool isNew)
    {
        var errors = new Dictionary<string, string>();
        var title = Text.Clean(input.Title);
        var statement = Text.Clean(input.Statement);
        var rationale = Text.Clean(input.Rationale);
        Text.Required(errors, "title", "Title", title, 100);
        Text.Required(errors, "statement", "Statement", statement, 4000);
        Text.MaxLength(errors, "rationale", "Rationale", rationale, 1000);

        string? priority;
        if (Text.Clean(input.Priority) is null && isNew) priority = "Should";
        else
        {
            priority = Priorities.Parse(input.Priority);
            if (priority is null) errors["priority"] = Text.Clean(input.Priority) is null
                ? "Priority is required: choose Must, Should, Could or Won't."
                : $"Priority \"{input.Priority}\" is not one of Must, Should, Could or Won't.";
        }

        string? status;
        if (Text.Clean(input.Status) is null && isNew) status = "Draft";
        else
        {
            status = Statuses.Parse(input.Status);
            if (status is null) errors["status"] = Text.Clean(input.Status) is null
                ? "Status is required: choose Draft, Proposed, Accepted or Rejected."
                : $"Status \"{input.Status}\" is not one of Draft, Proposed, Accepted or Rejected.";
            else if (isNew && status != "Draft") errors["status"] = "A new requirement is always Draft. Change its status after it has been created.";
        }

        Process? process = null;
        if (input.ProcessId is not null)
        {
            process = await db.Processes.FirstOrDefaultAsync(p => p.Id == input.ProcessId);
            if (process is null) errors["processId"] = "The chosen process no longer exists. Someone may have removed it; choose another or none.";
        }
        return (new CheckedRequirement(title, statement, rationale, priority, status, process), errors);
    }

    public Task<Outcome<RequirementView>> CreateRequirementAsync(RequirementInput input, string by) => Write(async db =>
    {
        var (v, errors) = await CheckRequirementAsync(db, input, true);
        if (errors.Count > 0) return Outcome<RequirementView>.Invalid(errors);
        var r = new Requirement
        {
            Title = v.Title!, Statement = v.Statement!, Rationale = v.Rationale,
            Priority = v.Priority!, Status = v.Status!, ProcessId = v.Process?.Id, Process = v.Process,
        };
        db.Requirements.Add(r);
        await db.SaveChangesAsync();
        db.ChangeRecords.Add(new ChangeRecord { RequirementId = r.Id, ChangedBy = by, ChangedAt = DateTime.UtcNow, Created = true });
        await db.SaveChangesAsync();
        return Outcome<RequirementView>.Ok(ToView(r));
    }, transactional: true);

    public Task<Outcome<RequirementView>> UpdateRequirementAsync(int number, RequirementInput input, string by) => Write(async db =>
    {
        var r = await db.Requirements.Include(x => x.Process).FirstOrDefaultAsync(x => x.Id == number);
        if (r is null) return Outcome<RequirementView>.NotFound($"There is no requirement {References.Of(number)}.");
        if (input.Version is null) return Outcome<RequirementView>.Invalid(new() { ["version"] = "Version is required: send the version you started from." });
        if (input.Version != r.Version) return Outcome<RequirementView>.Stale(ToView(r), StaleMessage("requirement"));
        var (v, errors) = await CheckRequirementAsync(db, input, false);
        if (errors.Count > 0) return Outcome<RequirementView>.Invalid(errors);

        var details = new List<ChangeDetail>();
        void Diff(string detail, string? before, string? after)
        {
            if (before != after) details.Add(new ChangeDetail { Detail = detail, Before = before, After = after });
        }
        Diff("Title", r.Title, v.Title);
        Diff("Statement", r.Statement, v.Statement);
        Diff("Rationale", r.Rationale, v.Rationale);
        Diff("Priority", Priorities.ToDisplay(r.Priority), Priorities.ToDisplay(v.Priority!));
        Diff("Status", r.Status, v.Status);
        if (r.ProcessId != v.Process?.Id) details.Add(new ChangeDetail { Detail = "Process", Before = r.Process?.Name, After = v.Process?.Name });

        if (details.Count > 0) // RULE-5: one record per save with a change; none when nothing changed.
        {
            r.Title = v.Title!; r.Statement = v.Statement!; r.Rationale = v.Rationale;
            r.Priority = v.Priority!; r.Status = v.Status!; r.ProcessId = v.Process?.Id; r.Process = v.Process;
            r.Version++;
            db.ChangeRecords.Add(new ChangeRecord { RequirementId = r.Id, ChangedBy = by, ChangedAt = DateTime.UtcNow, Details = details });
            await db.SaveChangesAsync();
        }
        return Outcome<RequirementView>.Ok((await GetRequirementAsync(number))!);
    }, () => GetRequirementAsync(number), "requirement");

    public async Task<List<CommentView>?> ListCommentsAsync(int number)
    {
        await using var db = await dbs.CreateDbContextAsync();
        if (!await db.Requirements.AnyAsync(r => r.Id == number)) return null;
        return await db.Comments.AsNoTracking().Where(c => c.RequirementId == number).OrderBy(c => c.Id)
            .Select(c => new CommentView(c.Id, c.Text, c.Author, c.WrittenAt)).ToListAsync();
    }

    public Task<Outcome<CommentView>> AddCommentAsync(int number, CommentInput input, string by) => Write(async db =>
    {
        if (!await db.Requirements.AnyAsync(r => r.Id == number)) return Outcome<CommentView>.NotFound($"There is no requirement {References.Of(number)}.");
        var errors = new Dictionary<string, string>();
        var text = Text.Clean(input.Text);
        Text.Required(errors, "text", "Comment text", text, 2000);
        if (errors.Count > 0) return Outcome<CommentView>.Invalid(errors);
        var c = new Comment { RequirementId = number, Text = text!, Author = by, WrittenAt = DateTime.UtcNow };
        db.Comments.Add(c); // RULE-6: no change record.
        await db.SaveChangesAsync();
        return Outcome<CommentView>.Ok(new CommentView(c.Id, c.Text, c.Author, c.WrittenAt));
    });

    public async Task<List<ChangeView>?> ListHistoryAsync(int number)
    {
        await using var db = await dbs.CreateDbContextAsync();
        if (!await db.Requirements.AnyAsync(r => r.Id == number)) return null;
        var records = await db.ChangeRecords.AsNoTracking().Include(c => c.Details)
            .Where(c => c.RequirementId == number).OrderByDescending(c => c.Id).ToListAsync();
        return records.Select(c => new ChangeView(c.Id, c.ChangedBy, c.ChangedAt, c.Created,
            c.Details.OrderBy(d => d.Id).Select(d => new ChangeDetailView(d.Detail, d.Before, d.After)).ToList())).ToList();
    }

    // ---------------------------------------------------------------- plumbing

    private async Task<Outcome<T>> Write<T>(Func<AppDb, Task<Outcome<T>>> action,
        Func<Task<T?>>? reload = null, string? thing = null, bool transactional = false)
    {
        await WriteLock.WaitAsync();
        try
        {
            for (var attempt = 0; ; attempt++)
            {
                await using var db = await dbs.CreateDbContextAsync();
                await using var tx = transactional ? await db.Database.BeginTransactionAsync() : null;
                try
                {
                    var result = await action(db);
                    if (tx is not null)
                    {
                        if (result.IsOk) await tx.CommitAsync(); else await tx.RollbackAsync();
                    }
                    return result;
                }
                catch (DbUpdateConcurrencyException) when (reload is not null)
                {
                    var current = await reload();
                    return current is null
                        ? Outcome<T>.NotFound($"This {thing} no longer exists. Someone may have removed it.")
                        : Outcome<T>.Stale(current, StaleMessage(thing!));
                }
                catch (DbUpdateException) when (attempt == 0)
                {
                    // A database constraint refused the save (someone else's change got in between).
                    // Nothing was saved; check again so the person gets the plain-words reason.
                }
            }
        }
        finally
        {
            WriteLock.Release();
        }
    }
}
