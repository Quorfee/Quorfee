namespace QfSpike.Services;

public record ActorRef(int Id, string Name);
public record ActorDto(int Id, string Name, string? Description, int ProcessCount, int Version);
public record ProcessDto(int Id, string Name, string? Description, List<ActorRef> Actors, int Version);
public record RequirementRow(int Id, string Reference, string Title, string Priority, string Status, int? ProcessId, string? ProcessName);
public record CommentDto(int Id, string Text, string Author, DateTime WrittenAt);
public record ChangeDetailDto(string Detail, string? Before, string? After);
public record ChangeDto(int Id, string ChangedBy, DateTime ChangedAt, bool Created, List<ChangeDetailDto> Changes);
public record RequirementDto(int Id, string Reference, string Title, string Statement, string? Rationale, string Priority, string Status,
    int? ProcessId, string? ProcessName, int Version, List<CommentDto> Comments, List<ChangeDto> History);
public record BlockerRef(int Id, string Name);

public class ActorInput
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public int? Version { get; set; }
}

public class ProcessInput
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public List<int>? ActorIds { get; set; }
    public int? Version { get; set; }
}

public class RequirementInput
{
    public string? Title { get; set; }
    public string? Statement { get; set; }
    /// <summary>Optional. Leaving it out of an API call keeps the current rationale; null or blank means none.</summary>
    public string? Rationale { get => rationale; set { rationale = value; RationaleGiven = true; } }
    string? rationale;
    [System.Text.Json.Serialization.JsonIgnore] public bool RationaleGiven { get; set; }
    public string? Priority { get; set; }
    public string? Status { get; set; }
    public int? ProcessId { get; set; }
    public int? Version { get; set; }
}

public class CommentInput
{
    public string? Text { get; set; }
}

public enum Outcome { Ok, Invalid, NotFound, Stale, InUse }

public class Result<T>
{
    public Outcome Outcome { get; init; }
    public T? Value { get; init; }
    public string Message { get; init; } = "";
    /// <summary>Field name to plain-words problem.</summary>
    public Dictionary<string, string> Errors { get; init; } = new();
    /// <summary>For Stale: what the thing is now (null if it was removed).</summary>
    public object? Current { get; init; }
    /// <summary>For InUse: what stops the removal.</summary>
    public List<BlockerRef> Blockers { get; init; } = new();
    public bool IsOk => Outcome == Outcome.Ok;

    public static Result<T> Ok(T v) => new() { Outcome = Outcome.Ok, Value = v };
    public static Result<T> Invalid(Dictionary<string, string> errors) => new()
    {
        Outcome = Outcome.Invalid, Errors = errors,
        Message = "Nothing was saved. " + string.Join(" ", errors.Values)
    };
    public static Result<T> NotFound(string what) => new() { Outcome = Outcome.NotFound, Message = $"{what} doesn't exist. It may have been removed." };
    public static Result<T> Stale(string message, object? current) => new() { Outcome = Outcome.Stale, Message = message, Current = current };
    public static Result<T> InUse(string message, List<BlockerRef> blockers) => new() { Outcome = Outcome.InUse, Message = message, Blockers = blockers };
}
