namespace PayLink.BuildingBlocks.Application.Contracts.Events;

/// <summary>
/// Abstraction over event delivery. Its implementation remains a composition and infrastructure concern.
/// </summary>
public interface IIntegrationEventPublisher
{
    Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : IIntegrationEvent;
}
