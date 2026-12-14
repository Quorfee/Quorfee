namespace Workbook.Data;

public class Actor
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Upper-invariant form of the name; unique, so names differing only in case clash.</summary>
    public string NameKey { get; set; } = "";
    public string? Description { get; set; }
    public int Version { get; set; } = 1;
    public List<ProcessActor> Processes { get; set; } = new();
}

public class Process
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string NameKey { get; set; } = "";
    public string? Description { get; set; }
    public int Version { get; set; } = 1;
    public List<ProcessActor> Actors { get; set; } = new();
}

/// <summary>Which actors a process involves.</summary>
public class ProcessActor
{
    public int ProcessId { get; set; }
    public Process Process { get; set; } = null!;
    public int ActorId { get; set; }
    public Actor Actor { get; set; } = null!;
}

public class Requirement
{
    /// <summary>The number in the reference REQ-{Id}. SQLite AUTOINCREMENT: never reused.</summary>
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Statement { get; set; } = "";
    public string? Rationale { get; set; }
    public string Priority { get; set; } = "Should";
    public string Status { get; set; } = "Draft";
    public int? ProcessId { get; set; }
    public Process? Process { get; set; }
    public int Version { get; set; } = 1;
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
    public bool Created { get; set; }
    public List<ChangeDetail> Details { get; set; } = new();
}

public class ChangeDetail
{
    public int Id { get; set; }
    public int ChangeRecordId { get; set; }
    public string Detail { get; set; } = "";
    public string? Before { get; set; }
    public string? After { get; set; }
}
