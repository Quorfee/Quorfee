namespace Workbook.Services;

public enum OutcomeKind { Ok, Invalid, NotFound, Stale, Blocked }

/// <summary>The result of an action: done, refused (with plain-words reasons), not found,
/// stale (someone else changed it first; Current holds what it is now) or blocked by other items.</summary>
public class Outcome<T>
{
    public OutcomeKind Kind { get; init; }
    public T? Value { get; init; }
    public T? Current { get; init; }
    public string? Message { get; init; }
    public Dictionary<string, string> Errors { get; init; } = new();
    public List<string> Blockers { get; init; } = new();

    public bool IsOk => Kind == OutcomeKind.Ok;

    public static Outcome<T> Ok(T value) => new() { Kind = OutcomeKind.Ok, Value = value };
    public static Outcome<T> Invalid(Dictionary<string, string> errors) => new()
    {
        Kind = OutcomeKind.Invalid,
        Errors = errors,
        Message = "Nothing was saved. " + string.Join(" ", errors.Values),
    };
    public static Outcome<T> NotFound(string message) => new() { Kind = OutcomeKind.NotFound, Message = message };
    public static Outcome<T> Stale(T? current, string message) => new() { Kind = OutcomeKind.Stale, Current = current, Message = message };
    public static Outcome<T> Blocked(string message, List<string> blockers) => new() { Kind = OutcomeKind.Blocked, Message = message, Blockers = blockers };
}
