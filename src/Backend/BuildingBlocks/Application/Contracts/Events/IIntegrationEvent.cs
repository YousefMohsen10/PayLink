namespace PayLink.BuildingBlocks.Application.Contracts.Events;

/// <summary>
/// Marker contract for facts published by one module for other modules to consume.
/// </summary>
public interface IIntegrationEvent
{
    Guid EventId { get; }

    DateTimeOffset OccurredAtUtc { get; }
}
