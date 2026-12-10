namespace HMS.Application.Services.Phase4;

/// <summary>
/// Converts hospital-local schedule dates and times to UTC timestamps using the hospital's configured TimeZoneId.
/// </summary>
public static class OpdTimeHelper
{
    public static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        if (!string.IsNullOrWhiteSpace(timeZoneId))
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId.Trim());
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    public static DateTime LocalToUtc(DateOnly date, TimeOnly time, string? timeZoneId)
    {
        var tz = ResolveTimeZone(timeZoneId);
        var unspecified = date.ToDateTime(time, DateTimeKind.Unspecified);
        if (tz.IsInvalidTime(unspecified))
        {
            unspecified = unspecified.AddHours(1);
        }

        return TimeZoneInfo.ConvertTimeToUtc(unspecified, tz);
    }

    public static DateTime LocalToUtc(DateTime localDateTime, string? timeZoneId)
    {
        var tz = ResolveTimeZone(timeZoneId);
        var unspecified = DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified);
        if (tz.IsInvalidTime(unspecified))
        {
            unspecified = unspecified.AddHours(1);
        }

        return TimeZoneInfo.ConvertTimeToUtc(unspecified, tz);
    }

    public static DateTime UtcToLocal(DateTime utcDateTime, string? timeZoneId)
    {
        var tz = ResolveTimeZone(timeZoneId);
        var utc = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
    }

    public static DateOnly GetTodayLocal(DateTime utcNow, string? timeZoneId)
    {
        var local = UtcToLocal(utcNow, timeZoneId);
        return DateOnly.FromDateTime(local);
    }
}
