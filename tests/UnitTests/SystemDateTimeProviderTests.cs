using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Infrastructure.Time;
using Xunit;

namespace PayLink.UnitTests;

public sealed class SystemDateTimeProviderTests
{
    [Fact]
    public void UtcNow_returns_a_utc_timestamp()
    {
        var provider = new SystemDateTimeProvider();

        var actual = provider.UtcNow;

        Assert.Equal(TimeSpan.Zero, actual.Offset);
        Assert.InRange(actual, DateTimeOffset.UtcNow.AddSeconds(-1), DateTimeOffset.UtcNow.AddSeconds(1));
    }

    [Fact]
    public void Cairo_day_bounds_compute_a_24_hour_utc_window_around_cairo_midnight()
    {
        // 2026-12-17 22:30:00 UTC is 2026-12-18 00:30:00 in Africa/Cairo (UTC+2)
        var utcInstant = new DateTimeOffset(2026, 12, 17, 22, 30, 0, TimeSpan.Zero);
        IDateTimeProvider clock = new FixedClock(utcInstant);

        var start = clock.CairoTodayStartUtc;
        var end = clock.CairoTodayEndUtc;

        Assert.Equal(new DateTimeOffset(2026, 12, 17, 22, 0, 0, TimeSpan.Zero), start);
        Assert.Equal(new DateTimeOffset(2026, 12, 18, 22, 0, 0, TimeSpan.Zero), end);
        Assert.True(utcInstant >= start && utcInstant < end);
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
