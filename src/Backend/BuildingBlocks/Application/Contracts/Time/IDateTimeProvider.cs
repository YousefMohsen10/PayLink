namespace PayLink.BuildingBlocks.Application.Contracts.Time;

/// <summary>
/// Provides the current UTC time without coupling application logic to the system clock.
/// </summary>
public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }

    DateTimeOffset CairoTodayStartUtc => CairoBusinessDay.GetTodayBoundsUtc(UtcNow).StartUtc;

    DateTimeOffset CairoTodayEndUtc => CairoBusinessDay.GetTodayBoundsUtc(UtcNow).EndUtcExclusive;
}
