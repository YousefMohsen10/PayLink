namespace PayLink.Modules.FraudChecks.Domain.ValueObjects;

/// <summary>
/// Computes UTC boundaries for an Africa/Cairo business day across Windows and Linux runtimes (AM-10).
/// </summary>
public static class CairoBusinessDay
{
    private static readonly Lazy<TimeZoneInfo> CairoTimeZone = new(ResolveCairoTimeZone);

    public static (DateTimeOffset StartUtc, DateTimeOffset EndUtcExclusive) GetUtcBounds(DateTimeOffset utcNow)
    {
        var tz = CairoTimeZone.Value;
        var utcInstant = utcNow.ToUniversalTime();
        var localNow = TimeZoneInfo.ConvertTime(utcInstant, tz);

        var localStart = new DateTime(localNow.Year, localNow.Month, localNow.Day, 0, 0, 0, DateTimeKind.Unspecified);
        var localEnd = localStart.AddDays(1);

        var startOffset = tz.GetUtcOffset(localStart);
        var endOffset = tz.GetUtcOffset(localEnd);

        var startUtc = new DateTimeOffset(localStart, startOffset).ToUniversalTime();
        var endUtc = new DateTimeOffset(localEnd, endOffset).ToUniversalTime();

        return (startUtc, endUtc);
    }

    private static TimeZoneInfo ResolveCairoTimeZone()
    {
        foreach (var id in new[] { "Africa/Cairo", "Egypt Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("Africa/Cairo", TimeSpan.FromHours(2), "Cairo Standard Time", "Cairo Standard Time");
    }
}
