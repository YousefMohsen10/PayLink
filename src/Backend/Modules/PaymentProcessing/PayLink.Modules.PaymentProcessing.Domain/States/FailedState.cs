using PayLink.Modules.PaymentProcessing.Domain.Entities;
using PayLink.Modules.PaymentProcessing.Domain.Enums;

namespace PayLink.Modules.PaymentProcessing.Domain.States;

public sealed class FailedState : PaymentStateBase
{
    public static readonly FailedState Instance = new();

    private FailedState()
    {
    }

    public override PaymentState State => PaymentState.Failed;

    public override bool CanTransitionTo(PaymentState targetState) =>
        targetState == PaymentState.Refunded;

    public override void Refund(Payment payment, DateTimeOffset changedAtUtc, string reason, Guid? actorId, string actorType) =>
        payment.ApplyStateTransition(RefundedState.Instance, reason, actorId, actorType, changedAtUtc);
}
