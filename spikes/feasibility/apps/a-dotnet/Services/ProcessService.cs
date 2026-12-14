using Microsoft.EntityFrameworkCore;
using QfSpike.Data;

namespace QfSpike.Services;

public class ProcessService(IDbContextFactory<AppDb> dbs)
{
    public async Task<List<ProcessDto>> List()
    {
        await using var db = await dbs.CreateDbContextAsync();
        var list = await db.Processes.AsNoTracking().Include(p => p.Actors).ThenInclude(pa => pa.Actor).ToListAsync();
        return list.Select(ToDto).OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public async Task<ProcessDto?> Get(int id)
    {
        await using var db = await dbs.CreateDbContextAsync();
        return await Load(db, id);
    }

    static async Task<ProcessDto?> Load(AppDb db, int id)
    {
        var p = await db.Processes.AsNoTracking().Include(p => p.Actors).ThenInclude(pa => pa.Actor).FirstOrDefaultAsync(p => p.Id == id);
        return p is null ? null : ToDto(p);
    }

    static ProcessDto ToDto(Process p) => new(p.Id, p.Name, p.Description,
        p.Actors.Select(pa => new ActorRef(pa.ActorId, pa.Actor.Name)).OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList(),
        p.Version);

    async Task<Dictionary<string, string>> Validate(AppDb db, int? id, string? name, string? description, List<int> actorIds)
    {
        var errors = new Dictionary<string, string>();
        Text.Required(errors, "name", "Name", name, 100);
        Text.Max(errors, "description", "Description", description, 2000);
        if (name is not null && !errors.ContainsKey("name"))
        {
            var key = Text.Key(name);
            var other = await db.Processes.AsNoTracking().FirstOrDefaultAsync(p => p.NameKey == key && p.Id != id);
            if (other is not null) errors["name"] = $"Another process is already called \"{other.Name}\". Process names must differ (ignoring upper and lower case).";
        }
        if (actorIds.Count == 0) errors["actors"] = "Choose at least one actor: a process always involves at least one actor.";
        else
        {
            var found = await db.Actors.Where(a => actorIds.Contains(a.Id)).CountAsync();
            if (found != actorIds.Count) errors["actors"] = "One or more of the chosen actors doesn't exist any more (someone may have removed it). Choose the actors again.";
        }
        return errors;
    }

    public async Task<Result<ProcessDto>> Create(ProcessInput input)
    {
        await using var db = await dbs.CreateDbContextAsync();
        var name = Text.Clean(input.Name);
        var description = Text.Clean(input.Description);
        var actorIds = (input.ActorIds ?? new()).Distinct().ToList();
        var errors = await Validate(db, null, name, description, actorIds);
        if (errors.Count > 0) return Result<ProcessDto>.Invalid(errors);
        var p = new Process { Name = name!, NameKey = Text.Key(name!), Description = description, Version = 1 };
        p.Actors = actorIds.Select(a => new ProcessActor { ActorId = a }).ToList();
        db.Processes.Add(p);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            await using var db2 = await dbs.CreateDbContextAsync();
            var again = await Validate(db2, null, name, description, actorIds);
            if (again.Count > 0) return Result<ProcessDto>.Invalid(again);
            throw;
        }
        return Result<ProcessDto>.Ok((await Load(db, p.Id))!);
    }

    public async Task<Result<ProcessDto>> Update(int id, ProcessInput input)
    {
        await using var db = await dbs.CreateDbContextAsync();
        var p = await db.Processes.Include(x => x.Actors).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return Result<ProcessDto>.NotFound("This process");
        if (input.Version is null) return Result<ProcessDto>.Invalid(new() { ["version"] = "Version is required: give the version of the process you started changing." });
        if (input.Version != p.Version) return Stale(await Load(db, id));
        var name = Text.Clean(input.Name);
        var description = Text.Clean(input.Description);
        var actorIds = (input.ActorIds ?? new()).Distinct().ToList();
        var errors = await Validate(db, id, name, description, actorIds);
        if (errors.Count > 0) return Result<ProcessDto>.Invalid(errors);
        var oldIds = p.Actors.Select(a => a.ActorId).ToHashSet();
        var actorsChanged = !oldIds.SetEquals(actorIds);
        if (p.Name == name && p.Description == description && !actorsChanged) return Result<ProcessDto>.Ok((await Load(db, id))!);
        p.Name = name!;
        p.NameKey = Text.Key(name!);
        p.Description = description;
        if (actorsChanged)
        {
            p.Actors.RemoveAll(a => !actorIds.Contains(a.ActorId));
            foreach (var a in actorIds.Where(a => !oldIds.Contains(a))) p.Actors.Add(new ProcessActor { ActorId = a });
        }
        p.Version++;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            await using var db2 = await dbs.CreateDbContextAsync();
            return Stale(await Load(db2, id));
        }
        catch (DbUpdateException)
        {
            await using var db2 = await dbs.CreateDbContextAsync();
            var again = await Validate(db2, id, name, description, actorIds);
            if (again.Count > 0) return Result<ProcessDto>.Invalid(again);
            throw;
        }
        return Result<ProcessDto>.Ok((await Load(db, id))!);
    }

    static Result<ProcessDto> Stale(ProcessDto? current) => Result<ProcessDto>.Stale(current is null
        ? "Someone else removed this process while you were working on it."
        : "Someone else changed this process after you opened it. Nothing was saved. Here is what it is now; make your change again if you still want it.", current);

    public async Task<Result<bool>> Delete(int id, int? version)
    {
        await using var db = await dbs.CreateDbContextAsync();
        var p = await db.Processes.FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return Result<bool>.NotFound("This process");
        if (version is not null && version != p.Version)
            return Result<bool>.Stale("Someone else changed this process after you opened it. Nothing was removed. Here is what it is now.", await Load(db, id));
        var blockers = await Blockers(db, id);
        if (blockers.Count > 0) return InUse(p.Name, blockers);
        db.Processes.Remove(p); // RULE-4: actor links go with it (cascade); actors stay.
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            await using var db2 = await dbs.CreateDbContextAsync();
            return Result<bool>.Stale("Someone else changed this process after you opened it. Nothing was removed.", await Load(db2, id));
        }
        catch (DbUpdateException)
        {
            await using var db2 = await dbs.CreateDbContextAsync();
            var again = await Blockers(db2, id);
            if (again.Count > 0) return InUse(p.Name, again);
            throw;
        }
        return Result<bool>.Ok(true);
    }

    static async Task<List<BlockerRef>> Blockers(AppDb db, int id) =>
        (await db.Requirements.AsNoTracking().Where(r => r.ProcessId == id).OrderBy(r => r.Id).Select(r => r.Id).ToListAsync())
        .Select(rid => new BlockerRef(rid, $"REQ-{rid}")).ToList();

    static Result<bool> InUse(string name, List<BlockerRef> blockers) => Result<bool>.InUse(
        $"The process \"{name}\" can't be removed because these requirements belong to it: {string.Join(", ", blockers.Select(b => b.Name))}. Move them to another process or to no process first.",
        blockers);
}
