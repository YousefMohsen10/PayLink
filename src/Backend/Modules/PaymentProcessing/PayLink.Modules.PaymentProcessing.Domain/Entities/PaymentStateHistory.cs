using PayLink.Modules.PaymentProcessing.Domain.Enums;

namespace PayLink.Modules.PaymentProcessing.Domain.Entities;

public sealed class PaymentStateHistory
{
    public Guid HistoryId { get; private set; }
    public Guid PaymentId { get; private set; }
    public PaymentState? PreviousState { get; private set; }
    public PaymentState NewState { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid? ActorId { get; private set; }
    public string ActorType { get; private set; } = "SYSTEM";
    public DateTimeOffset ChangedAtUtc { get; private set; }

    private PaymentStateHistory()
    {
    }

    public PaymentStateHistory(
        Guid paymentId,
        PaymentState? previousState,
        PaymentState newState,
        string reason,
        Guid? actorId,
        string actorType,
        DateTimeOffset changedAtUtc)
    {
        HistoryId = Guid.NewGuid();
        PaymentId = paymentId;
        PreviousState = previousState;
        NewState = newState;
        Reason = string.IsNullOrWhiteSpace(reason) ? $"Transitioned to {newState}" : reason.Trim();
        ActorId = actorId;
        ActorType = string.IsNullOrWhiteSpace(actorType) ? "SYSTEM" : actorType.Trim();
        ChangedAtUtc = changedAtUtc;
    }
}
