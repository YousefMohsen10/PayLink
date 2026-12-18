using PayLink.BuildingBlocks.Application.Contracts.Events;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Modules.Reconciliation.Application.Events;

public sealed class ReconciliationPaymentEventConsumer(ISettlementProcessor settlementProcessor) : IIntegrationEventHandler
{
    public bool CanHandle(IIntegrationEvent integrationEvent) => integrationEvent is PaymentNotificationEvent;

    public Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        if (integrationEvent is not PaymentNotificationEvent paymentEvent)
            throw new ArgumentException("Unsupported integration event.", nameof(integrationEvent));

        return settlementProcessor.RecordPaymentOutcomeAsync(new PaymentOutcomeProjection(
            paymentEvent.EventId,
            paymentEvent.PaymentId,
            paymentEvent.AccountId,
            paymentEvent.PaymentReference,
            paymentEvent.BillerName,
            paymentEvent.BillAmount,
            paymentEvent.ServiceFee,
            paymentEvent.TotalAmount,
            paymentEvent.EventType == PaymentNotificationEventType.Completed
                ? PaymentOutcomeStatus.Completed
                : PaymentOutcomeStatus.FailedRefunded,
            paymentEvent.OccurredAtUtc), cancellationToken);
    }
}
