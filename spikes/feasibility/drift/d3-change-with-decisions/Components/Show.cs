using System.Globalization;

namespace Workbook.Components;

public static class Show
{
    public static string Time(DateTime t) => t.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
    public static string OrNone(string? s) => string.IsNullOrEmpty(s) ? "(none)" : s;
}
