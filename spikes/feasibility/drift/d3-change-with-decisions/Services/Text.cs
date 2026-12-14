using System.Globalization;

namespace Workbook.Services;

public static class Text
{
    /// <summary>Trims; whitespace-only becomes null.</summary>
    public static string? Clean(string? s)
    {
        if (s is null) return null;
        var t = s.Trim();
        return t.Length == 0 ? null : t;
    }

    /// <summary>Length as a person counts it (one per user-perceived character).</summary>
    public static int Length(string s) => new StringInfo(s).LengthInTextElements;

    public static string Key(string name) => name.ToUpperInvariant();

    public static bool Contains(string haystack, string needle) =>
        haystack.Contains(needle, StringComparison.OrdinalIgnoreCase);

    public static void Required(Dictionary<string, string> errors, string field, string label, string? value, int max)
    {
        if (value is null) errors[field] = $"{label} is required.";
        else MaxLength(errors, field, label, value, max);
    }

    public static void MaxLength(Dictionary<string, string> errors, string field, string label, string? value, int max)
    {
        if (value is null) return;
        var n = Length(value);
        if (n > max) errors[field] = $"{label} can be at most {max} characters; it is {n}.";
    }

    /// <summary>Checks a person's name; returns the cleaned name, or null with an error message.</summary>
    public static string? CheckPersonName(string? raw, out string? error)
    {
        var name = Clean(raw);
        error = null;
        if (name is null) { error = "Your name is required."; return null; }
        if (name.Contains('\n') || name.Contains('\r')) { error = "Your name must be on one line."; return null; }
        if (Length(name) > 80) { error = "Your name can be at most 80 characters."; return null; }
        return name;
    }
}

public static class Priorities
{
    public static readonly string[] Display = ["Must", "Should", "Could", "Won't"];

    /// <summary>Accepts Must/Should/Could/Won't (any case, with or without the apostrophe); returns the stored form.</summary>
    public static string? Parse(string? s)
    {
        if (s is null) return null;
        var t = s.Trim().Replace("'", "").Replace("’", "");
        foreach (var p in new[] { "Must", "Should", "Could", "Wont" })
            if (string.Equals(t, p, StringComparison.OrdinalIgnoreCase)) return p;
        return null;
    }

    public static string ToDisplay(string stored) => stored == "Wont" ? "Won't" : stored;
}

public static class Statuses
{
    public static readonly string[] All = ["Draft", "Proposed", "Accepted", "Rejected"];

    public static string? Parse(string? s)
    {
        if (s is null) return null;
        var t = s.Trim();
        return All.FirstOrDefault(x => string.Equals(x, t, StringComparison.OrdinalIgnoreCase));
    }
}

public static class References
{
    public static string Of(int id) => $"REQ-{id}";

    /// <summary>Accepts "REQ-12" (any case) or "12".</summary>
    public static int? Parse(string? s)
    {
        if (s is null) return null;
        var t = s.Trim();
        if (t.StartsWith("REQ-", StringComparison.OrdinalIgnoreCase)) t = t[4..];
        return int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n > 0 ? n : null;
    }
}
