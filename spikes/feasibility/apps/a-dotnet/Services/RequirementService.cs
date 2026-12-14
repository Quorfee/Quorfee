using Microsoft.EntityFrameworkCore;
using QfSpike.Data;

namespace QfSpike.Services;

public class RequirementService(IDbContextFactory<AppDb> dbs)
{
    public const string NoProcess = "(none)";
    public const int TitleMax = 100, StatementMax = 4000, RationaleMax = 1000;

    /// <summary>All requirements, by reference number; optional case-insensitive text search over title and statement, and status filter.</summary>
    public async Task<List<RequirementRow>> List(string? search = null, ReqStatus? status = null)
    {
        await using var db = await dbs.CreateDbContextAsync();
        var q = db.Requirements.AsNoTracking();
        if (status is not null) q = q.Where(r => r.Status == status);
        var all = await q.OrderBy(r => r.Id)
            .Select(r => new { r.Id, r.Title, r.Statement, r.Priority, r.Status, r.ProcessId, ProcessName = r.Process == null ? null : r.Process.Name })
            .ToListAsync();
        var term = search?.Trim();
        // Searched in memory so "ignoring upper and lower case" holds for all letters, not only A-Z.
        if (!string.IsNullOrEmpty(term))
            all = all.Where(r => r.Title.Contains(term, StringComparison.CurrentCultureIgnoreCase)
                              || r.Statement.Contains(term, StringComparison.CurrentCultureIgnoreCase)).ToList();
        return all.Select(r => new RequirementRow(r.Id, $"REQ-{r.Id}", r.Title, Labels.Text(r.Priority), Labels.Text(r.Status), r.ProcessId, r.ProcessName)).ToList();
    }

    public async Task<RequirementDto?> Get(int id)
    {
        await using var db = await dbs.CreateDbContextAsync();
        return await Load(db, id);
    }

    static async Task<RequirementDto?> Load(AppDb db, int id)
    {
        var r = await db.Requirements.AsNoTracking().Include(x => x.Process).FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return null;
        var comments = await db.Comments.AsNoTracking().Where(c => c.RequirementId == id).OrderBy(c => c.Id)
            .Select(c => new CommentDto(c.Id, c.Text, c.Author, c.WrittenAt)).ToListAsync();
        var changes = await db.ChangeRecords.AsNoTracking().Include(c => c.Details).Where(c => c.RequirementId == id)
            .OrderByDescending(c => c.Id).ToListAsync();
        var history = changes.Select(c => new ChangeDto(c.Id, c.ChangedBy, Utc(c.ChangedAt), c.Created,
            c.Details.OrderBy(d => d.Id).Select(d => new ChangeDetailDto(d.Detail, d.Before, d.After)).ToList())).ToList();
        return new RequirementDto(r.Id, r.Reference, r.Title, r.Statement, r.Rationale, Labels.Text(r.Priority), Labels.Text(r.Status),
            r.ProcessId, r.Process?.Name, r.Version, comments.Select(c => c with { WrittenAt = Utc(c.WrittenAt) }).ToList(), history);
    }

    static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);

    record Clean(string? Title, string? Statement, string? Rationale, Priority Priority, ReqStatus Status, int? ProcessId, string? ProcessName);

    async Task<(Clean, Dictionary<string, string>)> Validate(AppDb db, RequirementInput input, bool isNew)
    {
        var errors = new Dictionary<string, string>();
        var title = Text.Clean(input.Title);
        var statement = Text.Clean(input.Statement);
        var rationale = Text.Clean(input.Rationale);
        Text.Required(errors, "title", "Title", title, TitleMax);
        Text.Required(errors, "statement", "Statement", statement, StatementMax);
        Text.Max(errors, "rationale", "Rationale", rationale, RationaleMax);

        var priority = Priority.Should;
        if (!string.IsNullOrWhiteSpace(input.Priority) && !Labels.TryParsePriority(input.Priority, out priority))
            errors["priority"] = "Priority must be one of Must, Should, Could or Won't.";
        else if (string.IsNullOrWhiteSpace(input.Priority) && !isNew)
            errors["priority"] = "Priority is required: choose Must, Should, Could or Won't.";

        var status = ReqStatus.Draft;
        if (isNew)
        {
            if (!string.IsNullOrWhiteSpace(input.Status) && (!Labels.TryParseStatus(input.Status, out var s) || s != ReqStatus.Draft))
                errors["status"] = "A new requirement always starts as Draft. Save it first, then change its status.";
        }
        else if (string.IsNullOrWhiteSpace(input.Status)) errors["status"] = "Status is required: choose Draft, Proposed, Accepted or Rejected.";
        else if (!Labels.TryParseStatus(input.Status, out status))
            errors["status"] = "Status must be one of Draft, Proposed, Accepted or Rejected.";

        string? processName = null;
        if (input.ProcessId is int pid)
        {
            processName = await db.Processes.AsNoTracking().Where(p => p.Id == pid).Select(p => p.Name).FirstOrDefaultAsync();
            if (processName is null) errors["process"] = "The chosen process doesn't exist any more (someone may have removed it). Choose another process or none.";
        }
        return (new Clean(title, statement, rationale, priority, status, input.ProcessId, processName), errors);
    }

    public async Task<Result<RequirementDto>> Create(RequirementInput input, string user)
    {
        await using var db = await dbs.CreateDbContextAsync();
        var (c, errors) = await Validate(db, input, isNew: true);
        if (errors.Count > 0) return Result<RequirementDto>.Invalid(errors);
        var now = DateTime.UtcNow;
        var r = new Requirement { Title = c.Title!, Statement = c.Statement!, Rationale = c.Rationale, Priority = c.Priority, Status = ReqStatus.Draft, ProcessId = c.ProcessId, Version = 1 };
        r.Changes.Add(new ChangeRecord { ChangedBy = user, ChangedAt = now, Created = true });
        db.Requirements.Add(r);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            await using var db2 = await dbs.CreateDbContextAsync();
            var (_, again) = await Validate(db2, input, true);
            if (again.Count > 0) return Result<RequirementDto>.Invalid(again);
            throw;
        }
        return Result<RequirementDto>.Ok((await Load(db, r.Id))!);
    }

    public async Task<Result<RequirementDto>> Update(int id, RequirementInput input, string user)
    {
        await using var db = await dbs.CreateDbContextAsync();
        var r = await db.Requirements.Include(x => x.Process).FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return Result<RequirementDto>.NotFound("This requirement");
        if (input.Version is null) return Result<RequirementDto>.Invalid(new() { ["version"] = "Version is required: give the version of the requirement you started changing." });
        if (input.Version != r.Version) return Stale(await Load(db, id));
        var (c, errors) = await Validate(db, input, isNew: false);
        if (errors.Count > 0) return Result<RequirementDto>.Invalid(errors);
        if (!input.RationaleGiven) c = c with { Rationale = r.Rationale }; // API call that leaves rationale out keeps it.

        var details = new List<ChangeDetail>();
        void Diff(string detail, string? before, string? after)
        {
            if (before != after) details.Add(new ChangeDetail { Detail = detail, Before = before, After = after });
        }
        Diff("Title", r.Title, c.Title);
        Diff("Statement", r.Statement, c.Statement);
        Diff("Rationale", r.Rationale, c.Rationale);
        Diff("Priority", Labels.Text(r.Priority), Labels.Text(c.Priority));
        Diff("Status", Labels.Text(r.Status), Labels.Text(c.Status));
        if (r.ProcessId != c.ProcessId) details.Add(new ChangeDetail { Detail = "Process", Before = r.Process?.Name, After = c.ProcessName });

        if (details.Count == 0) return Result<RequirementDto>.Ok((await Load(db, id))!); // RULE-5: nothing changed, no record.

        r.Title = c.Title!;
        r.Statement = c.Statement!;
        r.Rationale = c.Rationale;
        r.Priority = c.Priority;
        r.Status = c.Status;
        r.ProcessId = c.ProcessId;
        r.Version++;
        db.ChangeRecords.Add(new ChangeRecord { RequirementId = id, ChangedBy = user, ChangedAt = DateTime.UtcNow, Details = details });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            await using var db2 = await dbs.CreateDbContextAsync();
            return Stale(await Load(db2, id));
        }
        catch (DbUpdateException)
        {
            await using var db2 = await dbs.CreateDbContextAsync();
            var (_, again) = await Validate(db2, input, false);
            if (again.Count > 0) return Result<RequirementDto>.Invalid(again);
            throw;
        }
        return Result<RequirementDto>.Ok((await Load(db, id))!);
    }

    static Result<RequirementDto> Stale(RequirementDto? current) => Result<RequirementDto>.Stale(
        "Someone else changed this requirement after you opened it. Nothing was saved. Here is what it is now; make your change again if you still want it.", current);

    public async Task<Result<CommentDto>> AddComment(int id, CommentInput input, string user)
    {
        await using var db = await dbs.CreateDbContextAsync();
        if (!await db.Requirements.AnyAsync(r => r.Id == id)) return Result<CommentDto>.NotFound("This requirement");
        var text = Text.Clean(input.Text);
        var errors = new Dictionary<string, string>();
        Text.Required(errors, "text", "Comment", text, 2000);
        if (errors.Count > 0) return Result<CommentDto>.Invalid(errors);
        var c = new Comment { RequirementId = id, Text = text!, Author = user, WrittenAt = DateTime.UtcNow };
        db.Comments.Add(c); // RULE-6: no change record.
        await db.SaveChangesAsync();
        return Result<CommentDto>.Ok(new CommentDto(c.Id, c.Text, c.Author, Utc(c.WrittenAt)));
    }

    public static bool TryParseRef(string s, out int id)
    {
        s = s.Trim();
        if (s.StartsWith("REQ-", StringComparison.OrdinalIgnoreCase)) s = s[4..];
        return int.TryParse(s, out id) && id > 0;
    }
}
