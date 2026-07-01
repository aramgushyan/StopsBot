namespace Services.Classes;

public static class PermTime
{
    private static readonly TimeZoneInfo _tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Yekaterinburg");

    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _tz);
    public static DateOnly Today => DateOnly.FromDateTime(Now);
}
