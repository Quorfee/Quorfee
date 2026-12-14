using System.Globalization;

namespace QfSpike.Services;

public static class Text
{
    /// <summary>Trims; returns null for blank.</summary>
    public static string? Clean(string? s)
    {
        if (s is null) return null;
        var t = s.Replace("\r\n", "\n").Trim();
        return t.Length == 0 ? null : t;
    }

    /// <summary>Length as a person counts characters.</summary>
    public static int Len(string s) => new StringInfo(s).LengthInTextElements;

    public static string Key(string name) => name.ToUpperInvariant();

    public static void Required(Dictionary<string, string> errors, string field, string label, string? value, int max)
    {
        if (value is null) errors[field] = $"{label} is required.";
        else Max(errors, field, label, value, max);
    }

    public static void Max(Dictionary<string, string> errors, string field, string label, string? value, int max)
    {
        if (value is not null && Len(value) > max)
            errors[field] = $"{label} can be at most {max} characters; it has {Len(value)}.";
    }
}
