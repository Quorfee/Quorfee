using Workbook.Services;

namespace Workbook.Api;

/// <summary>The HTTP API under /api (the testing hook). It calls the same WorkbookService as the screens.</summary>
public static class ApiEndpoints
{
    public const string SessionHeader = "X-Session-Id";

    public static void MapWorkbookApi(this WebApplication app)
    {
        var api = app.MapGroup("/api").DisableAntiforgery();

        // ---- people
        api.MapPost("/session", async (SessionInput? body, WorkbookService s) =>
            ToHttp(await s.StartSessionAsync(body ?? new SessionInput(null)), StatusCodes.Status201Created));
        api.MapGet("/session", async (HttpContext ctx, WorkbookService s) =>
            await Who(ctx, s) is { } who ? Results.Ok(who) : NoName());

        // ---- actors
        api.MapGet("/actors", async (WorkbookService s) => Results.Ok(await s.ListActorsAsync()));
        api.MapGet("/actors/{id:int}", async (int id, WorkbookService s) =>
            await s.GetActorAsync(id) is { } a ? Results.Ok(a) : NotFound("There is no actor with that id."));
        api.MapPost("/actors", async (ActorInput? body, HttpContext ctx, WorkbookService s) =>
            await Who(ctx, s) is null ? NoName() : ToHttp(await s.CreateActorAsync(body ?? new(null, null)), StatusCodes.Status201Created));
        api.MapPut("/actors/{id:int}", async (int id, ActorInput? body, HttpContext ctx, WorkbookService s) =>
            await Who(ctx, s) is null ? NoName() : ToHttp(await s.UpdateActorAsync(id, body ?? new(null, null))));
        api.MapDelete("/actors/{id:int}", async (int id, int? version, HttpContext ctx, WorkbookService s) =>
            await Who(ctx, s) is null ? NoName() : ToHttp(await s.DeleteActorAsync(id, version), StatusCodes.Status204NoContent));

        // ---- processes
        api.MapGet("/processes", async (WorkbookService s) => Results.Ok(await s.ListProcessesAsync()));
        api.MapGet("/processes/{id:int}", async (int id, WorkbookService s) =>
            await s.GetProcessAsync(id) is { } p ? Results.Ok(p) : NotFound("There is no process with that id."));
        api.MapPost("/processes", async (ProcessInput? body, HttpContext ctx, WorkbookService s) =>
            await Who(ctx, s) is null ? NoName() : ToHttp(await s.CreateProcessAsync(body ?? new(null, null, null)), StatusCodes.Status201Created));
        api.MapPut("/processes/{id:int}", async (int id, ProcessInput? body, HttpContext ctx, WorkbookService s) =>
            await Who(ctx, s) is null ? NoName() : ToHttp(await s.UpdateProcessAsync(id, body ?? new(null, null, null))));
        api.MapDelete("/processes/{id:int}", async (int id, int? version, HttpContext ctx, WorkbookService s) =>
            await Who(ctx, s) is null ? NoName() : ToHttp(await s.DeleteProcessAsync(id, version), StatusCodes.Status204NoContent));

        // ---- requirements
        api.MapGet("/requirements", async (string? search, string? status, WorkbookService s) =>
            ToHttp(await s.ListRequirementsAsync(search, status)));
        api.MapGet("/requirements/{reference}", async (string reference, WorkbookService s) =>
            Labels.TryParseReference(reference, out var n) && await s.GetRequirementAsync(n) is { } r
                ? Results.Ok(r) : NotFound($"There is no requirement {reference}."));
        api.MapPost("/requirements", async (RequirementInput? body, HttpContext ctx, WorkbookService s) =>
            await Who(ctx, s) is not { } who ? NoName()
                : ToHttp(await s.CreateRequirementAsync(body ?? new(null, null, null, null, null, null), who.Name), StatusCodes.Status201Created));
        api.MapPut("/requirements/{reference}", async (string reference, RequirementInput? body, HttpContext ctx, WorkbookService s) =>
        {
            if (await Who(ctx, s) is not { } who) return NoName();
            if (!Labels.TryParseReference(reference, out var n)) return NotFound($"There is no requirement {reference}.");
            return ToHttp(await s.UpdateRequirementAsync(n, body ?? new(null, null, null, null, null, null), who.Name));
        });
        api.MapGet("/requirements/{reference}/comments", async (string reference, WorkbookService s) =>
            Labels.TryParseReference(reference, out var n) && await s.GetRequirementAsync(n) is { } r
                ? Results.Ok(r.Comments) : NotFound($"There is no requirement {reference}."));
        api.MapPost("/requirements/{reference}/comments", async (string reference, CommentInput? body, HttpContext ctx, WorkbookService s) =>
        {
            if (await Who(ctx, s) is not { } who) return NoName();
            if (!Labels.TryParseReference(reference, out var n)) return NotFound($"There is no requirement {reference}.");
            return ToHttp(await s.AddCommentAsync(n, body ?? new(null), who.Name), StatusCodes.Status201Created);
        });
        api.MapGet("/requirements/{reference}/history", async (string reference, WorkbookService s) =>
            Labels.TryParseReference(reference, out var n) && await s.GetRequirementAsync(n) is { } r
                ? Results.Ok(r.History) : NotFound($"There is no requirement {reference}."));

        // Lists the choices the screens offer.
        api.MapGet("/choices", () => Results.Ok(new { priorities = Labels.Priorities, statuses = Labels.Statuses }));

        api.MapFallback(() => NotFound("There is no such API address."));
    }

    private static async Task<SessionView?> Who(HttpContext ctx, WorkbookService s)
    {
        var raw = ctx.Request.Headers[SessionHeader].ToString();
        return Guid.TryParse(raw, out var id) ? await s.GetSessionAsync(id) : null;
    }

    private static IResult NoName() => Results.Json(new
    {
        code = "no_name",
        message = $"Please give your name first: POST /api/session with {{\"name\": \"...\"}}, then send the sessionId you get back in the {SessionHeader} header."
    }, statusCode: StatusCodes.Status401Unauthorized);

    private static IResult NotFound(string message) =>
        Results.Json(new { code = "not_found", message }, statusCode: StatusCodes.Status404NotFound);

    private static IResult ToHttp<T>(Result<T> r, int okStatus = StatusCodes.Status200OK) => r.Outcome switch
    {
        Outcome.Ok when okStatus == StatusCodes.Status204NoContent => Results.NoContent(),
        Outcome.Ok => Results.Json(r.Value, statusCode: okStatus),
        Outcome.Invalid => Results.Json(new { code = "invalid", message = r.Message, errors = r.Errors }, statusCode: 400),
        Outcome.NotFound => NotFound(r.Message),
        Outcome.InUse => Results.Json(new { code = "in_use", message = r.Message, blockers = r.Blockers }, statusCode: 409),
        Outcome.Stale => Results.Json(new { code = "changed_by_someone_else", message = r.Message, current = r.Current }, statusCode: 409),
        Outcome.NoName => NoName(),
        _ => Results.StatusCode(500)
    };
}
