using PayLink.Modules.PaymentProcessing.Domain.Entities;
using PayLink.Modules.PaymentProcessing.Domain.Enums;

namespace PayLink.Modules.PaymentProcessing.Domain.States;

/// <summary>
/// State pattern contract enforcing the exact 8-state, 9-transition PayLink payment lifecycle (§2.5).
/// </summary>
public interface IPaymentState
{
    PaymentState State { get; }
    bool IsTerminal { get; }

    bool CanTransitionTo(PaymentState targetState);

    void HoldFunds(Payment payment, DateTimeOffset changedAtUtc, string reason, Guid? actorId, string actorType);
    void Reject(Payment payment, string reason, DateTimeOffset changedAtUtc, Guid? actorId, string actorType);
    void SendToBiller(Payment payment, DateTimeOffset changedAtUtc, string reason, Guid? actorId, string actorType);
    void Complete(Payment payment, string? billerReference, DateTimeOffset completedAtUtc, string reason, Guid? actorId, string actorType);
    void Fail(Payment payment, string reason, DateTimeOffset changedAtUtc, Guid? actorId, string actorType);
    void MarkUnknown(Payment payment, string reason, DateTimeOffset changedAtUtc, Guid? actorId, string actorType);
    void Refund(Payment payment, DateTimeOffset changedAtUtc, string reason, Guid? actorId, string actorType);
}
