namespace QfWorkbook.Components.Shared;

public static class Show
{
    /// <summary>Dates and times are shown in UTC, to the minute.</summary>
    public static string When(DateTime utc) => utc.ToString("yyyy-MM-dd HH:mm") + " UTC";

    public static string Value(string? v) => string.IsNullOrEmpty(v) ? "(none)" : v;
}
