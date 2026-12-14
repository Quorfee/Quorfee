using System.Globalization;
using Workbook.Data;

namespace Workbook.Services;

// ---- Inputs (also the JSON request bodies of the API) ----
public record SessionInput(string? Name);
public record ActorInput(string? Name, string? Description, int? Version = null);
public record ProcessInput(string? Name, string? Description, List<int>? ActorIds, int? Version = null);
public record RequirementInput(string? Title, string? Statement, string? Rationale, string? Priority,
    string? Status, int? ProcessId, int? Version = null);
public record CommentInput(string? Text);

// ---- Outputs (also the JSON response bodies of the API) ----
public record SessionView(Guid SessionId, string Name);
public record NamedRef(int Id, string Name);
public record ActorRow(int Id, string Name, string? Description, int ProcessCount, int Version);
public record ActorView(int Id, string Name, string? Description, int Version, List<NamedRef> Processes);
public record ProcessView(int Id, string Name, string? Description, int Version, List<NamedRef> Actors, List<string> Requirements);
public record RequirementRow(int Number, string Reference, string Title, string Priority, string Status,
    int? ProcessId, string? ProcessName, int Version);
public record CommentView(int Id, string Text, string Author, DateTime WrittenAt);
public record ChangeDetailView(string Detail, string? Before, string? After);
public record ChangeRecordView(int Id, string ChangedBy, DateTime ChangedAt, bool Created, List<ChangeDetailView> Changes);
public record RequirementView(int Number, string Reference, string Title, string Statement, string? Rationale,
    string Priority, string Status, int? ProcessId, string? ProcessName, int Version,
    List<CommentView> Comments, List<ChangeRecordView> History);

public enum Outcome { Ok, Invalid, NotFound, InUse, Stale, NoName }

/// <summary>The result of an action: either a value, or a refusal explained in plain words.</summary>
public sealed class Result<T>
{
    public Outcome Outcome { get; init; }
    public T? Value { get; init; }
    public string Message { get; init; } = "";
    /// <summary>For Invalid: detail name (camelCase, as in the API) to a plain-words problem.</summary>
    public Dictionary<string, string> Errors { get; init; } = new();
    /// <summary>For Stale: what the thing is now.</summary>
    public object? Current { get; init; }
    /// <summary>For InUse: what stops the removal.</summary>
    public List<string> Blockers { get; init; } = new();
    public bool Ok => Outcome == Outcome.Ok;

    public static Result<T> Success(T value) => new() { Outcome = Outcome.Ok, Value = value };
    public static Result<T> Invalid(Dictionary<string, string> errors) => new()
    {
        Outcome = Outcome.Invalid, Errors = errors,
        Message = "Nothing was saved. " + string.Join(" ", errors.Values)
    };
    public static Result<T> NotFound(string message) => new() { Outcome = Outcome.NotFound, Message = message };
    public static Result<T> InUse(string message, List<string> blockers) => new() { Outcome = Outcome.InUse, Message = message, Blockers = blockers };
    public static Result<T> Stale(string message, object current) => new() { Outcome = Outcome.Stale, Message = message, Current = current };
    public static Result<T> NoName() => new() { Outcome = Outcome.NoName, Message = "Please give your name before making changes." };
}

public static class Labels
{
    public static readonly string[] Priorities = ["Must", "Should", "Could", "Won't"];
    public static readonly string[] Statuses = ["Draft", "Proposed", "Accepted", "Rejected"];

    public static string Of(Priority p) => p == Priority.Wont ? "Won't" : p.ToString();
    public static string Of(RequirementStatus s) => s.ToString();

    public static bool TryParsePriority(string? text, out Priority p)
    {
        p = Priority.Should;
        switch ((text ?? "").Trim().Replace("\u2019", "'").ToUpperInvariant())
        {
            case "MUST": p = Priority.Must; return true;
            case "SHOULD": p = Priority.Should; return true;
            case "COULD": p = Priority.Could; return true;
            case "WON'T": case "WONT": p = Priority.Wont; return true;
            default: return false;
        }
    }

    public static bool TryParseStatus(string? text, out RequirementStatus s)
    {
        s = RequirementStatus.Draft;
        var t = (text ?? "").Trim();
        return t.Length > 0 && !int.TryParse(t, out _) && Enum.TryParse(t, true, out s);
    }

    public static string Reference(int number) => "REQ-" + number.ToString(CultureInfo.InvariantCulture);

    /// <summary>Accepts "REQ-12", "req-12" or "12".</summary>
    public static bool TryParseReference(string? text, out int number)
    {
        var t = (text ?? "").Trim();
        if (t.StartsWith("REQ-", StringComparison.OrdinalIgnoreCase)) t = t[4..];
        return int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out number) && number > 0;
    }
}
