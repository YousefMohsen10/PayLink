using PayLink.Modules.PaymentProcessing.Domain.Entities;
using PayLink.Modules.PaymentProcessing.Domain.Enums;

namespace PayLink.Modules.PaymentProcessing.Domain.States;

public sealed class InitiatedState : PaymentStateBase
{
    public static readonly InitiatedState Instance = new();

    private InitiatedState()
    {
    }

    public override PaymentState State => PaymentState.Initiated;

    public override bool CanTransitionTo(PaymentState targetState) =>
        targetState is PaymentState.FundsHeld or PaymentState.Rejected;

    public override void HoldFunds(Payment payment, DateTimeOffset changedAtUtc, string reason, Guid? actorId, string actorType) =>
        payment.ApplyStateTransition(FundsHeldState.Instance, reason, actorId, actorType, changedAtUtc);

    public override void Reject(Payment payment, string reason, DateTimeOffset changedAtUtc, Guid? actorId, string actorType)
    {
        payment.SetFailureReason(reason);
        payment.ApplyStateTransition(RejectedState.Instance, reason, actorId, actorType, changedAtUtc);
    }
}
