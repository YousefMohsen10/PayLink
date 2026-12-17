using PayLink.Modules.PaymentProcessing.Domain.Entities;
using PayLink.Modules.PaymentProcessing.Domain.Enums;

namespace PayLink.Modules.PaymentProcessing.Domain.States;

public sealed class FundsHeldState : PaymentStateBase
{
    public static readonly FundsHeldState Instance = new();

    private FundsHeldState()
    {
    }

    public override PaymentState State => PaymentState.FundsHeld;

    public override bool CanTransitionTo(PaymentState targetState) =>
        targetState == PaymentState.SentToBiller;

    public override void SendToBiller(Payment payment, DateTimeOffset changedAtUtc, string reason, Guid? actorId, string actorType) =>
        payment.ApplyStateTransition(SentToBillerState.Instance, reason, actorId, actorType, changedAtUtc);
}
