using QfSpike.Data;
using QfSpike.Services;

namespace QfSpike.Api;

/// <summary>JSON test hook under /api offering every action the screens offer. See README.md.</summary>
public static class ApiEndpoints
{
    public const string NameCookie = "qf_name";
    public const string NameHeader = "X-User-Name";

    public static void MapApi(this WebApplication app)
    {
        var api = app.MapGroup("/api").DisableAntiforgery();

        // --- Who is using the app -------------------------------------------------------------
        api.MapPost("/session", (SessionInput input, HttpContext http) =>
        {
            var (name, problem) = People.Check(input.Name);
            if (problem is not null) return Invalid(new() { ["name"] = problem });
            http.Response.Cookies.Append(NameCookie, Uri.EscapeDataString(name!), new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, IsEssential = true });
            return Results.Ok(new { name });
        });
        api.MapGet("/session", (HttpContext http) => Results.Ok(new { name = NameOf(http) }));
        api.MapDelete("/session", (HttpContext http) => { http.Response.Cookies.Delete(NameCookie); return Results.NoContent(); });

        // --- Actors ---------------------------------------------------------------------------
        api.MapGet("/actors", async (ActorService s) => Results.Ok(await s.List()));
        api.MapGet("/actors/{id:int}", async (int id, ActorService s) =>
            await s.Get(id) is { } a ? Results.Ok(a) : NotFound("This actor"));
        api.MapPost("/actors", async (ActorInput input, ActorService s, HttpContext http) =>
            NeedName(http) ?? ToHttp(await s.Create(input), created: v => $"/api/actors/{v.Id}"));
        api.MapPut("/actors/{id:int}", async (int id, ActorInput input, ActorService s, HttpContext http) =>
            NeedName(http) ?? ToHttp(await s.Update(id, input)));
        api.MapDelete("/actors/{id:int}", async (int id, int? version, ActorService s, HttpContext http) =>
            NeedName(http) ?? ToHttp(await s.Delete(id, version), noContent: true));

        // --- Processes ------------------------------------------------------------------------
        api.MapGet("/processes", async (ProcessService s) => Results.Ok(await s.List()));
        api.MapGet("/processes/{id:int}", async (int id, ProcessService s) =>
            await s.Get(id) is { } p ? Results.Ok(p) : NotFound("This process"));
        api.MapPost("/processes", async (ProcessInput input, ProcessService s, HttpContext http) =>
            NeedName(http) ?? ToHttp(await s.Create(input), created: v => $"/api/processes/{v.Id}"));
        api.MapPut("/processes/{id:int}", async (int id, ProcessInput input, ProcessService s, HttpContext http) =>
            NeedName(http) ?? ToHttp(await s.Update(id, input)));
        api.MapDelete("/processes/{id:int}", async (int id, int? version, ProcessService s, HttpContext http) =>
            NeedName(http) ?? ToHttp(await s.Delete(id, version), noContent: true));

        // --- Requirements ---------------------------------------------------------------------
        api.MapGet("/requirements", async (string? search, string? status, RequirementService s) =>
        {
            ReqStatus? st = null;
            if (!string.IsNullOrWhiteSpace(status))
            {
                if (!Labels.TryParseStatus(status, out var parsed)) return Invalid(new() { ["status"] = "Status must be one of Draft, Proposed, Accepted or Rejected." });
                st = parsed;
            }
            return Results.Ok(await s.List(search, st));
        });
        api.MapGet("/requirements/{reference}", async (string reference, RequirementService s) =>
            RequirementService.TryParseRef(reference, out var id) && await s.Get(id) is { } r ? Results.Ok(r) : NotFound("This requirement"));
        api.MapPost("/requirements", async (RequirementInput input, RequirementService s, HttpContext http) =>
            NeedName(http) ?? ToHttp(await s.Create(input, NameOf(http)!), created: v => $"/api/requirements/{v.Reference}"));
        api.MapPut("/requirements/{reference}", async (string reference, RequirementInput input, RequirementService s, HttpContext http) =>
            NeedName(http) ?? (RequirementService.TryParseRef(reference, out var id) ? ToHttp(await s.Update(id, input, NameOf(http)!)) : NotFound("This requirement")));
        api.MapGet("/requirements/{reference}/comments", async (string reference, RequirementService s) =>
            RequirementService.TryParseRef(reference, out var id) && await s.Get(id) is { } r ? Results.Ok(r.Comments) : NotFound("This requirement"));
        api.MapPost("/requirements/{reference}/comments", async (string reference, CommentInput input, RequirementService s, HttpContext http) =>
            NeedName(http) ?? (RequirementService.TryParseRef(reference, out var id) ? ToHttp(await s.AddComment(id, input, NameOf(http)!), created: c => $"/api/requirements/REQ-{id}/comments") : NotFound("This requirement")));
        api.MapGet("/requirements/{reference}/history", async (string reference, RequirementService s) =>
            RequirementService.TryParseRef(reference, out var id) && await s.Get(id) is { } r ? Results.Ok(r.History) : NotFound("This requirement"));

        // Choices offered by the screens.
        api.MapGet("/choices", () => Results.Ok(new
        {
            priorities = Labels.Priorities.Select(Labels.Text),
            statuses = Labels.Statuses.Select(Labels.Text),
            newRequirement = new { priority = "Should", status = "Draft" }
        }));
    }

    public record SessionInput(string? Name);

    static string? NameOf(HttpContext http)
    {
        var raw = http.Request.Headers[NameHeader].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(raw) && http.Request.Cookies.TryGetValue(NameCookie, out var c)) raw = Uri.UnescapeDataString(c);
        var (name, _) = People.Check(raw);
        return name;
    }

    static IResult? NeedName(HttpContext http) => NameOf(http) is null
        ? Results.Json(new { error = "nameRequired", message = "Give your name first (POST /api/session, or send the X-User-Name header). It is shown as the author of your comments and changes." }, statusCode: 401)
        : null;

    static IResult NotFound(string what) => Results.Json(new { error = "notFound", message = $"{what} doesn't exist." }, statusCode: 404);

    static IResult Invalid(Dictionary<string, string> errors) => ToHttp(Result<object>.Invalid(errors));

    static IResult ToHttp<T>(Result<T> r, Func<T, string>? created = null, bool noContent = false) => r.Outcome switch
    {
        Outcome.Ok when noContent => Results.NoContent(),
        Outcome.Ok when created is not null => Results.Created(created(r.Value!), r.Value),
        Outcome.Ok => Results.Ok(r.Value),
        Outcome.Invalid => Results.Json(new { error = "invalid", message = r.Message, errors = r.Errors }, statusCode: 400),
        Outcome.NotFound => Results.Json(new { error = "notFound", message = r.Message }, statusCode: 404),
        Outcome.Stale => Results.Json(new { error = "stale", message = r.Message, current = r.Current }, statusCode: 409),
        Outcome.InUse => Results.Json(new { error = "inUse", message = r.Message, blockers = r.Blockers }, statusCode: 409),
        _ => Results.StatusCode(500)
    };
}
