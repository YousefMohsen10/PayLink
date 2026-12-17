namespace PayLink.BuildingBlocks.Application.Contracts.Events;

/// <summary>Receives integration events published across module boundaries.</summary>
public interface IIntegrationEventHandler
{
    bool CanHandle(IIntegrationEvent integrationEvent);

    Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken = default);
}
