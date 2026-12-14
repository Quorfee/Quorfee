namespace QfSpike.Services;

public static class People
{
    public const int MaxName = 80;

    /// <summary>Returns the cleaned name or a plain-words problem.</summary>
    public static (string? Name, string? Problem) Check(string? raw)
    {
        var name = Text.Clean(raw);
        if (name is null) return (null, "Your name is required. It is shown as the author of your comments and changes.");
        if (name.Contains('\n')) return (null, "Your name must be on one line.");
        if (Text.Len(name) > MaxName) return (null, $"Your name can be at most {MaxName} characters; it has {Text.Len(name)}.");
        return (name, null);
    }
}

/// <summary>The name of the person using this browser tab's live connection (one per Blazor circuit).</summary>
public class CurrentPerson
{
    public string? Name { get; private set; }
    public bool Loaded { get; set; }
    public event Action? Changed;
    public void Set(string? name) { Name = name; Changed?.Invoke(); }
}
