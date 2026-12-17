using System.Diagnostics;
using PayLink.BuildingBlocks.Application.Contracts.Events;

namespace PayLink.BuildingBlocks.Infrastructure.Events;

/// <summary>Dispatches integration facts to in-process module observers.</summary>
public sealed class InProcessIntegrationEventPublisher(
    IEnumerable<IIntegrationEventHandler> handlers) : IIntegrationEventPublisher
{
    public async Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : IIntegrationEvent
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        foreach (var handler in handlers.Where(handler => handler.CanHandle(integrationEvent)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await handler.HandleAsync(integrationEvent, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                // Event consumers run after the owning module commits. A notification outage
                // must not turn a completed payment into a failed payment response.
                Trace.TraceError("Integration event handler {0} failed for {1}: {2}",
                    handler.GetType().FullName, integrationEvent.GetType().FullName, exception);
            }
        }
    }
}
