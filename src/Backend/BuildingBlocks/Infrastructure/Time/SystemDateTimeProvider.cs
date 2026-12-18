using PayLink.BuildingBlocks.Application.Contracts.Time;

namespace PayLink.BuildingBlocks.Infrastructure.Time;

/// <summary>
/// Production implementation of <see cref="IDateTimeProvider"/> backed by the system UTC clock.
/// </summary>
public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public DateTimeOffset CairoTodayStartUtc => CairoBusinessDay.GetTodayBoundsUtc(UtcNow).StartUtc;

    public DateTimeOffset CairoTodayEndUtc => CairoBusinessDay.GetTodayBoundsUtc(UtcNow).EndUtcExclusive;
}
