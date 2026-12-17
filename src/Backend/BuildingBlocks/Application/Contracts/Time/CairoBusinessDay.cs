namespace PayLink.BuildingBlocks.Application.Contracts.Time;

/// <summary>
/// Computes UTC boundaries for the Africa/Cairo business day across Windows and Linux runtimes.
/// </summary>
public static class CairoBusinessDay
{
    private static readonly Lazy<TimeZoneInfo> CairoTimeZone = new(ResolveCairoTimeZone);

    public static (DateTimeOffset StartUtc, DateTimeOffset EndUtcExclusive) GetTodayBoundsUtc(DateTimeOffset utcNow)
    {
        var timeZone = CairoTimeZone.Value;
        var utcInstant = utcNow.ToUniversalTime();
        var localNow = TimeZoneInfo.ConvertTime(utcInstant, timeZone);

        var localStart = new DateTime(localNow.Year, localNow.Month, localNow.Day, 0, 0, 0, DateTimeKind.Unspecified);
        var localEnd = localStart.AddDays(1);

        var startUtc = new DateTimeOffset(localStart, timeZone.GetUtcOffset(localStart)).ToUniversalTime();
        var endUtc = new DateTimeOffset(localEnd, timeZone.GetUtcOffset(localEnd)).ToUniversalTime();

        return (startUtc, endUtc);
    }

    private static TimeZoneInfo ResolveCairoTimeZone()
    {
        foreach (var timeZoneId in new[] { "Africa/Cairo", "Egypt Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone(
            "Africa/Cairo",
            TimeSpan.FromHours(2),
            "Cairo Standard Time",
            "Cairo Standard Time");
    }
}
