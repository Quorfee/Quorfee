namespace Workbook.Data;

public enum Priority { Must, Should, Could, Wont }

public enum RequirementStatus { Draft, Proposed, Accepted, Rejected }

public class Actor
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Upper-cased name, used to keep names unique ignoring case.</summary>
    public string NameKey { get; set; } = "";
    public string? Description { get; set; }
    public int Version { get; set; } = 1;
    public List<Process> Processes { get; set; } = new();
}

public class Process
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string NameKey { get; set; } = "";
    public string? Description { get; set; }
    public int Version { get; set; } = 1;
    public List<Actor> Actors { get; set; } = new();
}

public class Requirement
{
    /// <summary>The number in the reference REQ-n. SQLite AUTOINCREMENT guarantees it is never reused.</summary>
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Statement { get; set; } = "";
    public string? Rationale { get; set; }
    public Priority Priority { get; set; } = Priority.Should;
    public RequirementStatus Status { get; set; } = RequirementStatus.Draft;
    public int? ProcessId { get; set; }
    public Process? Process { get; set; }
    public int Version { get; set; } = 1;
    public List<Comment> Comments { get; set; } = new();
    public List<ChangeRecord> Changes { get; set; } = new();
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
    /// <summary>True for the record written when the requirement was created.</summary>
    public bool IsCreation { get; set; }
    public List<ChangeDetail> Details { get; set; } = new();
}

public class ChangeDetail
{
    public int Id { get; set; }
    public int ChangeRecordId { get; set; }
    public int Position { get; set; }
    /// <summary>Title, Statement, Rationale, Priority, Status or Process.</summary>
    public string Detail { get; set; } = "";
    public string? Before { get; set; }
    public string? After { get; set; }
}

public class UserSession
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public DateTime StartedAt { get; set; }
}
