namespace QfWorkbook.Services;

// What people send in.
public record ActorInput(string? Name, string? Description, int? Version = null);
public record ProcessInput(string? Name, string? Description, List<int>? ActorIds, int? Version = null);
public record RequirementInput(string? Title, string? Statement, string? Priority, string? Status, int? ProcessId, int? Version = null);
public record CommentInput(string? Text);

// What the app shows.
public record NamedRef(int Id, string Name);
public record ActorView(int Id, string Name, string? Description, int Version, int ProcessCount, List<NamedRef> Processes);
public record ProcessView(int Id, string Name, string? Description, int Version, List<NamedRef> Actors);
public record RequirementSummary(string Reference, string Title, string Priority, string Status, int? ProcessId, string? ProcessName);
public record CommentView(int Id, string Text, string Author, DateTime WrittenAt);
public record ChangeItemView(string Detail, string? Before, string? After);
public record ChangeView(int Id, string ChangedBy, DateTime ChangedAt, string Kind, List<ChangeItemView> Changes);
public record RequirementView(
    string Reference, string Title, string Statement, string Priority, string Status,
    int? ProcessId, string? ProcessName, int Version,
    List<CommentView> Comments, List<ChangeView> History);

public enum OutcomeKind { Ok, Invalid, NameRequired, NotFound, Conflict, InUse }

/// <summary>The result of an action: either the value, or why it was refused.</summary>
public class Outcome<T>
{
    public OutcomeKind Kind { get; init; }
    public T? Value { get; init; }
    public string Message { get; init; } = "";
    /// <summary>Problems per detail (key is the detail's name in lower camel case).</summary>
    public Dictionary<string, List<string>> Errors { get; init; } = new();
    /// <summary>For a conflict: the thing as it is now (null if it was removed).</summary>
    public object? Current { get; init; }
    /// <summary>For a refused removal: what is in the way.</summary>
    public List<string> BlockedBy { get; init; } = new();

    public bool IsOk => Kind == OutcomeKind.Ok;

    public static Outcome<T> Ok(T value) => new() { Kind = OutcomeKind.Ok, Value = value };
    public static Outcome<T> Invalid(Dictionary<string, List<string>> errors) =>
        new() { Kind = OutcomeKind.Invalid, Errors = errors, Message = "Nothing was saved. Please correct the details shown." };
    public static Outcome<T> NameRequired() =>
        new() { Kind = OutcomeKind.NameRequired, Message = "Please give your name before making changes." };
    public static Outcome<T> NotFound(string message) => new() { Kind = OutcomeKind.NotFound, Message = message };
    public static Outcome<T> Conflict(string message, object? current) =>
        new() { Kind = OutcomeKind.Conflict, Message = message, Current = current };
    public static Outcome<T> InUse(string message, List<string> blockedBy) =>
        new() { Kind = OutcomeKind.InUse, Message = message, BlockedBy = blockedBy };
}
