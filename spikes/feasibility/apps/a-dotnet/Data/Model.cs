namespace QfSpike.Data;

public enum Priority { Must, Should, Could, Wont }
public enum ReqStatus { Draft, Proposed, Accepted, Rejected }

public class Actor
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Upper-cased name, unique: enforces "no two actors share a name, ignoring case".</summary>
    public string NameKey { get; set; } = "";
    public string? Description { get; set; }
    public int Version { get; set; }
    public List<ProcessActor> Processes { get; set; } = new();
}

public class Process
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string NameKey { get; set; } = "";
    public string? Description { get; set; }
    public int Version { get; set; }
    public List<ProcessActor> Actors { get; set; } = new();
}

public class ProcessActor
{
    public int ProcessId { get; set; }
    public Process Process { get; set; } = null!;
    public int ActorId { get; set; }
    public Actor Actor { get; set; } = null!;
}

public class Requirement
{
    /// <summary>Also the number in the reference (REQ-{Id}). SQLite AUTOINCREMENT never reuses a number.</summary>
    public int Id { get; set; }
    public string Reference => $"REQ-{Id}";
    public string Title { get; set; } = "";
    public string Statement { get; set; } = "";
    /// <summary>Optional: why the business needs it.</summary>
    public string? Rationale { get; set; }
    public Priority Priority { get; set; } = Priority.Should;
    public ReqStatus Status { get; set; } = ReqStatus.Draft;
    public int? ProcessId { get; set; }
    public Process? Process { get; set; }
    public int Version { get; set; }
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
    public bool Created { get; set; }
    public List<ChangeDetail> Details { get; set; } = new();
}

public class ChangeDetail
{
    public int Id { get; set; }
    public int ChangeRecordId { get; set; }
    /// <summary>Title, Statement, Rationale, Priority, Status or Process.</summary>
    public string Detail { get; set; } = "";
    public string? Before { get; set; }
    public string? After { get; set; }
}

public static class Labels
{
    public static readonly Priority[] Priorities = { Priority.Must, Priority.Should, Priority.Could, Priority.Wont };
    public static readonly ReqStatus[] Statuses = { ReqStatus.Draft, ReqStatus.Proposed, ReqStatus.Accepted, ReqStatus.Rejected };

    public static string Text(Priority p) => p == Priority.Wont ? "Won't" : p.ToString();
    public static string Text(ReqStatus s) => s.ToString();

    public static bool TryParsePriority(string? s, out Priority p)
    {
        p = Priority.Should;
        if (s is null) return false;
        var k = s.Trim().Replace("'", "").Replace("’", "");
        foreach (var v in Priorities)
            if (string.Equals(v.ToString(), k, StringComparison.OrdinalIgnoreCase)) { p = v; return true; }
        return false;
    }

    public static bool TryParseStatus(string? s, out ReqStatus st)
    {
        st = ReqStatus.Draft;
        if (s is null) return false;
        foreach (var v in Statuses)
            if (string.Equals(v.ToString(), s.Trim(), StringComparison.OrdinalIgnoreCase)) { st = v; return true; }
        return false;
    }
}
