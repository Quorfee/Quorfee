using QfWorkbook.Services;

namespace QfWorkbook.Api;

/// <summary>The HTTP API under /api: every action the screens offer, with JSON bodies.</summary>
public static class ApiEndpoints
{
    public const string PersonHeader = "X-Person-Name";
    public const string PersonCookie = "qf-person";

    public record SessionInput(string? Name);

    public static void MapWorkbookApi(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        // ---- who is using the app
        api.MapGet("/session", (HttpContext http) => Results.Ok(new { name = PersonOf(http) }));
        api.MapPut("/session", (HttpContext http, SessionInput input) => SetSession(http, input));
        api.MapPost("/session", (HttpContext http, SessionInput input) => SetSession(http, input));
        api.MapDelete("/session", (HttpContext http) =>
        {
            http.Response.Cookies.Delete(PersonCookie);
            return Results.NoContent();
        });

        api.MapGet("/options", () => Results.Ok(new { priorities = Data.Priorities.All, statuses = Data.Statuses.All }));

        // ---- actors
        api.MapGet("/actors", async (Workbook wb) => Results.Ok(await wb.ListActorsAsync()));
        api.MapGet("/actors/{id:int}", async (Workbook wb, int id) =>
            await wb.GetActorAsync(id) is { } a ? Results.Ok(a) : NotFound($"There is no actor with id {id}."));
        api.MapPost("/actors", async (HttpContext http, Workbook wb, ActorInput input) =>
            ToResult(await wb.CreateActorAsync(PersonOf(http), input), created: v => $"/api/actors/{v.Id}"));
        api.MapPut("/actors/{id:int}", async (HttpContext http, Workbook wb, int id, ActorInput input) =>
            ToResult(await wb.UpdateActorAsync(PersonOf(http), id, input)));
        api.MapDelete("/actors/{id:int}", async (HttpContext http, Workbook wb, int id, int? version) =>
            ToResult(await wb.DeleteActorAsync(PersonOf(http), id, version), noContent: true));

        // ---- processes
        api.MapGet("/processes", async (Workbook wb) => Results.Ok(await wb.ListProcessesAsync()));
        api.MapGet("/processes/{id:int}", async (Workbook wb, int id) =>
            await wb.GetProcessAsync(id) is { } p ? Results.Ok(p) : NotFound($"There is no process with id {id}."));
        api.MapPost("/processes", async (HttpContext http, Workbook wb, ProcessInput input) =>
            ToResult(await wb.CreateProcessAsync(PersonOf(http), input), created: v => $"/api/processes/{v.Id}"));
        api.MapPut("/processes/{id:int}", async (HttpContext http, Workbook wb, int id, ProcessInput input) =>
            ToResult(await wb.UpdateProcessAsync(PersonOf(http), id, input)));
        api.MapDelete("/processes/{id:int}", async (HttpContext http, Workbook wb, int id, int? version) =>
            ToResult(await wb.DeleteProcessAsync(PersonOf(http), id, version), noContent: true));

        // ---- requirements
        api.MapGet("/requirements", async (Workbook wb, string? search, string? status) =>
            Results.Ok(await wb.ListRequirementsAsync(search, status)));
        api.MapGet("/requirements/{reference}", async (Workbook wb, string reference) =>
            await wb.GetRequirementAsync(reference) is { } r ? Results.Ok(r) : NotFound($"There is no requirement {reference}."));
        api.MapPost("/requirements", async (HttpContext http, Workbook wb, RequirementInput input) =>
            ToResult(await wb.CreateRequirementAsync(PersonOf(http), input), created: v => $"/api/requirements/{v.Reference}"));
        api.MapPut("/requirements/{reference}", async (HttpContext http, Workbook wb, string reference, RequirementInput input) =>
            ToResult(await wb.UpdateRequirementAsync(PersonOf(http), reference, input)));

        // ---- discussion and history
        api.MapGet("/requirements/{reference}/comments", async (Workbook wb, string reference) =>
            await wb.GetRequirementAsync(reference) is { } r ? Results.Ok(r.Comments) : NotFound($"There is no requirement {reference}."));
        api.MapPost("/requirements/{reference}/comments", async (HttpContext http, Workbook wb, string reference, CommentInput input) =>
            ToResult(await wb.AddCommentAsync(PersonOf(http), reference, input), created: _ => $"/api/requirements/{reference}/comments"));
        api.MapGet("/requirements/{reference}/history", async (Workbook wb, string reference) =>
            await wb.GetRequirementAsync(reference) is { } r ? Results.Ok(r.History) : NotFound($"There is no requirement {reference}."));
    }

    private static IResult SetSession(HttpContext http, SessionInput input)
    {
        var problem = Workbook.CheckPersonName(input.Name);
        if (problem != null)
            return Results.BadRequest(new { code = "invalid", message = problem, errors = new Dictionary<string, string[]> { ["name"] = [problem] } });
        var name = Workbook.CleanPersonName(input.Name)!;
        http.Response.Cookies.Append(PersonCookie, Uri.EscapeDataString(name),
            new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, Path = "/" });
        return Results.Ok(new { name });
    }

    /// <summary>The person's name: from the X-Person-Name header, else from the session cookie.</summary>
    public static string? PersonOf(HttpContext http)
    {
        string? raw = http.Request.Headers[PersonHeader].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(raw)) raw = http.Request.Cookies[PersonCookie];
        if (string.IsNullOrWhiteSpace(raw)) return null;
        try { raw = Uri.UnescapeDataString(raw); } catch { /* use as given */ }
        return Workbook.CleanPersonName(raw);
    }

    private static IResult NotFound(string message) => Results.NotFound(new { code = "not-found", message });

    private static IResult ToResult<T>(Outcome<T> o, Func<T, string>? created = null, bool noContent = false) => o.Kind switch
    {
        OutcomeKind.Ok when noContent => Results.NoContent(),
        OutcomeKind.Ok when created != null => Results.Created(created(o.Value!), o.Value),
        OutcomeKind.Ok => Results.Ok(o.Value),
        OutcomeKind.Invalid => Results.BadRequest(new { code = "invalid", message = o.Message, errors = o.Errors }),
        OutcomeKind.NameRequired => Results.BadRequest(new
        {
            code = "name-required", message = o.Message,
            errors = new Dictionary<string, string[]> { ["person"] = [o.Message] },
        }),
        OutcomeKind.NotFound => NotFound(o.Message),
        OutcomeKind.Conflict => Results.Conflict(new { code = "conflict", message = o.Message, current = o.Current }),
        OutcomeKind.InUse => Results.Conflict(new { code = "in-use", message = o.Message, blockedBy = o.BlockedBy }),
        _ => Results.StatusCode(500),
    };
}
