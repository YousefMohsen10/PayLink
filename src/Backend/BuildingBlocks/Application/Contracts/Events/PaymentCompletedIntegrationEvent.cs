namespace PayLink.BuildingBlocks.Application.Contracts.Events;

/// <summary>
/// Integration event published when a payment transitions to the terminal Completed state.
/// </summary>
public sealed record PaymentCompletedIntegrationEvent(
    Guid EventId,
    Guid PaymentId,
    string Reference,
    Guid PayerAccountId,
    string BillerCode,
    decimal BillAmount,
    decimal ServiceFee,
    decimal AgentCommission,
    DateTimeOffset CompletedAtUtc) : IIntegrationEvent
{
    public DateTimeOffset OccurredAtUtc => CompletedAtUtc;
}
