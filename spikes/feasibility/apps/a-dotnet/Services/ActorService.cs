using Microsoft.EntityFrameworkCore;
using QfSpike.Data;

namespace QfSpike.Services;

public class ActorService(IDbContextFactory<AppDb> dbs)
{
    public async Task<List<ActorDto>> List()
    {
        await using var db = await dbs.CreateDbContextAsync();
        var list = await db.Actors.AsNoTracking()
            .Select(a => new ActorDto(a.Id, a.Name, a.Description, a.Processes.Count, a.Version))
            .ToListAsync();
        return list.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public async Task<ActorDto?> Get(int id)
    {
        await using var db = await dbs.CreateDbContextAsync();
        return await Load(db, id);
    }

    static Task<ActorDto?> Load(AppDb db, int id) => db.Actors.AsNoTracking().Where(a => a.Id == id)
        .Select(a => new ActorDto(a.Id, a.Name, a.Description, a.Processes.Count, a.Version))
        .FirstOrDefaultAsync();

    async Task<Dictionary<string, string>> Validate(AppDb db, int? id, string? name, string? description)
    {
        var errors = new Dictionary<string, string>();
        Text.Required(errors, "name", "Name", name, 80);
        Text.Max(errors, "description", "Description", description, 1000);
        if (name is not null && !errors.ContainsKey("name"))
        {
            var key = Text.Key(name);
            var other = await db.Actors.AsNoTracking().FirstOrDefaultAsync(a => a.NameKey == key && a.Id != id);
            if (other is not null) errors["name"] = $"Another actor is already called \"{other.Name}\". Actor names must differ (ignoring upper and lower case).";
        }
        return errors;
    }

    public async Task<Result<ActorDto>> Create(ActorInput input)
    {
        await using var db = await dbs.CreateDbContextAsync();
        var name = Text.Clean(input.Name);
        var description = Text.Clean(input.Description);
        var errors = await Validate(db, null, name, description);
        if (errors.Count > 0) return Result<ActorDto>.Invalid(errors);
        var actor = new Actor { Name = name!, NameKey = Text.Key(name!), Description = description, Version = 1 };
        db.Actors.Add(actor);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            await using var db2 = await dbs.CreateDbContextAsync();
            var again = await Validate(db2, null, name, description);
            if (again.Count > 0) return Result<ActorDto>.Invalid(again);
            throw;
        }
        return Result<ActorDto>.Ok((await Load(db, actor.Id))!);
    }

    public async Task<Result<ActorDto>> Update(int id, ActorInput input)
    {
        await using var db = await dbs.CreateDbContextAsync();
        var actor = await db.Actors.FirstOrDefaultAsync(a => a.Id == id);
        if (actor is null) return Result<ActorDto>.NotFound("This actor");
        if (input.Version is null) return Result<ActorDto>.Invalid(new() { ["version"] = "Version is required: give the version of the actor you started changing." });
        if (input.Version != actor.Version) return Stale(await Load(db, id));
        var name = Text.Clean(input.Name);
        var description = Text.Clean(input.Description);
        var errors = await Validate(db, id, name, description);
        if (errors.Count > 0) return Result<ActorDto>.Invalid(errors);
        if (actor.Name == name && actor.Description == description) return Result<ActorDto>.Ok((await Load(db, id))!);
        actor.Name = name!;
        actor.NameKey = Text.Key(name!);
        actor.Description = description;
        actor.Version++;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            await using var db2 = await dbs.CreateDbContextAsync();
            return Stale(await Load(db2, id));
        }
        catch (DbUpdateException)
        {
            await using var db2 = await dbs.CreateDbContextAsync();
            var again = await Validate(db2, id, name, description);
            if (again.Count > 0) return Result<ActorDto>.Invalid(again);
            throw;
        }
        return Result<ActorDto>.Ok((await Load(db, id))!);
    }

    static Result<ActorDto> Stale(ActorDto? current) => Result<ActorDto>.Stale(current is null
        ? "Someone else removed this actor while you were working on it."
        : "Someone else changed this actor after you opened it. Nothing was saved. Here is what it is now; make your change again if you still want it.", current);

    public async Task<Result<bool>> Delete(int id, int? version)
    {
        await using var db = await dbs.CreateDbContextAsync();
        var actor = await db.Actors.FirstOrDefaultAsync(a => a.Id == id);
        if (actor is null) return Result<bool>.NotFound("This actor");
        if (version is not null && version != actor.Version)
            return Result<bool>.Stale("Someone else changed this actor after you opened it. Nothing was removed. Here is what it is now.", await Load(db, id));
        var blockers = await Blockers(db, id);
        if (blockers.Count > 0) return InUse(actor.Name, blockers);
        db.Actors.Remove(actor);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            await using var db2 = await dbs.CreateDbContextAsync();
            return Result<bool>.Stale("Someone else changed this actor after you opened it. Nothing was removed.", await Load(db2, id));
        }
        catch (DbUpdateException)
        {
            await using var db2 = await dbs.CreateDbContextAsync();
            var again = await Blockers(db2, id);
            if (again.Count > 0) return InUse(actor.Name, again);
            throw;
        }
        return Result<bool>.Ok(true);
    }

    static Task<List<BlockerRef>> Blockers(AppDb db, int id) => db.ProcessActors.AsNoTracking()
        .Where(pa => pa.ActorId == id).OrderBy(pa => pa.Process.Name)
        .Select(pa => new BlockerRef(pa.ProcessId, pa.Process.Name)).ToListAsync();

    static Result<bool> InUse(string name, List<BlockerRef> blockers) => Result<bool>.InUse(
        $"The actor \"{name}\" can't be removed because these processes involve it: {string.Join(", ", blockers.Select(b => b.Name))}. Remove it from those processes first.",
        blockers);
}
