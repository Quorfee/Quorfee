namespace QfSpike.Components.Shared;

public static class When
{
    public static string Show(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("yyyy-MM-dd HH:mm") + " UTC";
}
