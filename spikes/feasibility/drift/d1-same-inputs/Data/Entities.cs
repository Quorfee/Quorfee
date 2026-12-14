namespace QfWorkbook.Data;

public class Actor
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Name in upper case, used to keep names unique ignoring case.</summary>
    public string NameKey { get; set; } = "";
    public string? Description { get; set; }
    /// <summary>Bumped on every change; used to detect that someone else saved first.</summary>
    public int Version { get; set; }
    public List<Process> Processes { get; set; } = new();
}

public class Process
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string NameKey { get; set; } = "";
    public string? Description { get; set; }
    public int Version { get; set; }
    public List<Actor> Actors { get; set; } = new();
}

public class Requirement
{
    public int Id { get; set; }
    /// <summary>The number in the reference REQ-n.</summary>
    public int Number { get; set; }
    public string Title { get; set; } = "";
    public string Statement { get; set; } = "";
    public string Priority { get; set; } = Priorities.Should;
    public string Status { get; set; } = Statuses.Draft;
    public int? ProcessId { get; set; }
    public Process? Process { get; set; }
    public int Version { get; set; }
    public List<Comment> Comments { get; set; } = new();
    public List<ChangeRecord> Changes { get; set; } = new();

    public string Reference => "REQ-" + Number;
}

public class Comment
{
    public int Id { get; set; }
    public int RequirementId { get; set; }
    public string Text { get; set; } = "";
    public string Author { get; set; } = "";
    public DateTime WrittenAt { get; set; }
}

public class ChangeRecord
{
    public int Id { get; set; }
    public int RequirementId { get; set; }
    public string ChangedBy { get; set; } = "";
    public DateTime ChangedAt { get; set; }
    /// <summary>"Created" or "Changed".</summary>
    public string Kind { get; set; } = "";
    public List<ChangeItem> Items { get; set; } = new();
}

public class ChangeItem
{
    public int Id { get; set; }
    public int ChangeRecordId { get; set; }
    /// <summary>Title, Statement, Priority, Status or Process.</summary>
    public string Detail { get; set; } = "";
    public string? Before { get; set; }
    public string? After { get; set; }
}

/// <summary>Holds the last requirement number handed out, so numbers are never reused.</summary>
public class Counter
{
    public string Name { get; set; } = "";
    public int Value { get; set; }
}

public static class Priorities
{
    public const string Must = "Must", Should = "Should", Could = "Could", Wont = "Won't";
    public static readonly string[] All = { Must, Should, Could, Wont };
}

public static class Statuses
{
    public const string Draft = "Draft", Proposed = "Proposed", Accepted = "Accepted", Rejected = "Rejected";
    public static readonly string[] All = { Draft, Proposed, Accepted, Rejected };
}
