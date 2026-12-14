using Workbook.Services;

namespace Workbook.Api;

/// <summary>JSON test hook under /api, offering every action the screens offer.</summary>
public static class ApiEndpoints
{
    public const string NameHeader = "X-User-Name";
    public const string NameCookie = "qf_name";

    public record SessionInput(string? Name);

    public static void MapWorkbookApi(this WebApplication app)
    {
        var api = app.MapGroup("/api").DisableAntiforgery();

        // ---- the person's name
        api.MapGet("/session", (HttpContext http) => Results.Ok(new { name = PersonName(http) }));
        api.MapPost("/session", (HttpContext http, SessionInput input) =>
        {
            var name = Text.CheckPersonName(input.Name, out var error);
            if (name is null) return Invalid(new() { ["name"] = error! });
            http.Response.Cookies.Append(NameCookie, Uri.EscapeDataString(name),
                new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, Path = "/" });
            return Results.Ok(new { name });
        });
        api.MapDelete("/session", (HttpContext http) =>
        {
            http.Response.Cookies.Delete(NameCookie, new CookieOptions { Path = "/" });
            return Results.Ok(new { name = (string?)null });
        });

        api.MapGet("/options", () => Results.Ok(new { priorities = Priorities.Display, statuses = Statuses.All }));

        // ---- actors
        api.MapGet("/actors", async (WorkbookService s) => Results.Ok(await s.ListActorsAsync()));
        api.MapGet("/actors/{id:int}", async (WorkbookService s, int id) =>
            await s.GetActorAsync(id) is { } a ? Results.Ok(a) : NotFound($"There is no actor with id {id}."));
        api.MapPost("/actors", async (HttpContext http, WorkbookService s, ActorInput input) =>
            Need(http) ?? ToResult(await s.CreateActorAsync(input), created: v => $"/api/actors/{v.Id}"));
        api.MapPut("/actors/{id:int}", async (HttpContext http, WorkbookService s, int id, ActorInput input) =>
            Need(http) ?? ToResult(await s.UpdateActorAsync(id, input)));
        api.MapDelete("/actors/{id:int}", async (HttpContext http, WorkbookService s, int id, int? version) =>
            Need(http) ?? ToResult(await s.RemoveActorAsync(id, version), removed: true));

        // ---- processes
        api.MapGet("/processes", async (WorkbookService s) => Results.Ok(await s.ListProcessesAsync()));
        api.MapGet("/processes/{id:int}", async (WorkbookService s, int id) =>
            await s.GetProcessAsync(id) is { } p ? Results.Ok(p) : NotFound($"There is no process with id {id}."));
        api.MapPost("/processes", async (HttpContext http, WorkbookService s, ProcessInput input) =>
            Need(http) ?? ToResult(await s.CreateProcessAsync(input), created: v => $"/api/processes/{v.Id}"));
        api.MapPut("/processes/{id:int}", async (HttpContext http, WorkbookService s, int id, ProcessInput input) =>
            Need(http) ?? ToResult(await s.UpdateProcessAsync(id, input)));
        api.MapDelete("/processes/{id:int}", async (HttpContext http, WorkbookService s, int id, int? version) =>
            Need(http) ?? ToResult(await s.RemoveProcessAsync(id, version), removed: true));

        // ---- requirements
        api.MapGet("/requirements", async (WorkbookService s, string? search, string? status) =>
        {
            if (!string.IsNullOrWhiteSpace(status) && Statuses.Parse(status) is null)
                return Invalid(new() { ["status"] = $"Status \"{status}\" is not one of Draft, Proposed, Accepted or Rejected." });
            return Results.Ok(await s.ListRequirementsAsync(search, status));
        });
        api.MapGet("/requirements/{reference}", async (WorkbookService s, string reference) =>
            References.Parse(reference) is int n && await s.GetRequirementAsync(n) is { } r
                ? Results.Ok(r) : NotFound($"There is no requirement {reference}."));
        api.MapPost("/requirements", async (HttpContext http, WorkbookService s, RequirementInput input) =>
            Need(http, out var by) ?? ToResult(await s.CreateRequirementAsync(input, by!), created: v => $"/api/requirements/{v.Reference}"));
        api.MapPut("/requirements/{reference}", async (HttpContext http, WorkbookService s, string reference, RequirementInput input) =>
        {
            if (Need(http, out var by) is { } no) return no;
            if (References.Parse(reference) is not int n) return NotFound($"There is no requirement {reference}.");
            return ToResult(await s.UpdateRequirementAsync(n, input, by!));
        });
        api.MapGet("/requirements/{reference}/comments", async (WorkbookService s, string reference) =>
            References.Parse(reference) is int n && await s.ListCommentsAsync(n) is { } list
                ? Results.Ok(list) : NotFound($"There is no requirement {reference}."));
        api.MapPost("/requirements/{reference}/comments", async (HttpContext http, WorkbookService s, string reference, CommentInput input) =>
        {
            if (Need(http, out var by) is { } no) return no;
            if (References.Parse(reference) is not int n) return NotFound($"There is no requirement {reference}.");
            return ToResult(await s.AddCommentAsync(n, input, by!), created: c => $"/api/requirements/{References.Of(n)}/comments");
        });
        api.MapGet("/requirements/{reference}/history", async (WorkbookService s, string reference) =>
            References.Parse(reference) is int n && await s.ListHistoryAsync(n) is { } list
                ? Results.Ok(list) : NotFound($"There is no requirement {reference}."));
    }

    /// <summary>The person's name: X-User-Name header (may be percent-encoded) or the qf_name cookie.</summary>
    public static string? PersonName(HttpContext http)
    {
        string? raw = http.Request.Headers[NameHeader].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(raw)) raw = http.Request.Cookies[NameCookie];
        if (string.IsNullOrWhiteSpace(raw)) return null;
        try { raw = Uri.UnescapeDataString(raw); } catch (UriFormatException) { }
        return Text.CheckPersonName(raw, out _);
    }

    private static IResult? Need(HttpContext http) => Need(http, out _);

    private static IResult? Need(HttpContext http, out string? name)
    {
        name = PersonName(http);
        if (name is not null) return null;
        var raw = http.Request.Headers[NameHeader].FirstOrDefault() ?? http.Request.Cookies[NameCookie];
        Text.CheckPersonName(raw, out var why);
        return Results.Json(new
        {
            error = "name_required",
            message = $"{why} Give your name first: POST /api/session with {{\"name\": \"...\"}}, or send the {NameHeader} header.",
        }, statusCode: StatusCodes.Status401Unauthorized);
    }

    private static IResult NotFound(string message) =>
        Results.Json(new { error = "not_found", message }, statusCode: StatusCodes.Status404NotFound);

    private static IResult Invalid(Dictionary<string, string> errors) =>
        Results.Json(new { error = "invalid", message = "Nothing was saved. " + string.Join(" ", errors.Values), errors },
            statusCode: StatusCodes.Status400BadRequest);

    private static IResult ToResult<T>(Outcome<T> o, Func<T, string>? created = null, bool removed = false) => o.Kind switch
    {
        OutcomeKind.Ok when removed => Results.Ok(new { removed = o.Value }),
        OutcomeKind.Ok when created is not null => Results.Created(created(o.Value!), o.Value),
        OutcomeKind.Ok => Results.Ok(o.Value),
        OutcomeKind.Invalid => Invalid(o.Errors),
        OutcomeKind.NotFound => NotFound(o.Message!),
        OutcomeKind.Stale => Results.Json(new { error = "conflict", message = o.Message, current = o.Current }, statusCode: StatusCodes.Status409Conflict),
        OutcomeKind.Blocked => Results.Json(new { error = "blocked", message = o.Message, blockers = o.Blockers }, statusCode: StatusCodes.Status409Conflict),
        _ => Results.StatusCode(500),
    };
}
