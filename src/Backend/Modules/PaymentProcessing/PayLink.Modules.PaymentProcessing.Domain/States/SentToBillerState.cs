using PayLink.Modules.PaymentProcessing.Domain.Entities;
using PayLink.Modules.PaymentProcessing.Domain.Enums;

namespace PayLink.Modules.PaymentProcessing.Domain.States;

public sealed class SentToBillerState : PaymentStateBase
{
    public static readonly SentToBillerState Instance = new();

    private SentToBillerState()
    {
    }

    public override PaymentState State => PaymentState.SentToBiller;

    public override bool CanTransitionTo(PaymentState targetState) =>
        targetState is PaymentState.Completed or PaymentState.Failed or PaymentState.Unknown;

    public override void Complete(Payment payment, string? billerReference, DateTimeOffset completedAtUtc, string reason, Guid? actorId, string actorType)
    {
        payment.RecordCompletionMetadata(billerReference, completedAtUtc);
        payment.ApplyStateTransition(CompletedState.Instance, reason, actorId, actorType, completedAtUtc);
    }

    public override void Fail(Payment payment, string reason, DateTimeOffset changedAtUtc, Guid? actorId, string actorType)
    {
        payment.SetFailureReason(reason);
        payment.ApplyStateTransition(FailedState.Instance, reason, actorId, actorType, changedAtUtc);
    }

    public override void MarkUnknown(Payment payment, string reason, DateTimeOffset changedAtUtc, Guid? actorId, string actorType)
    {
        payment.SetFailureReason(reason);
        payment.ApplyStateTransition(UnknownState.Instance, reason, actorId, actorType, changedAtUtc);
    }
}
