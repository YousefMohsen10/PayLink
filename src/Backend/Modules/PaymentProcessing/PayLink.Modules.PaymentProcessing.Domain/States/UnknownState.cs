using PayLink.Modules.PaymentProcessing.Domain.Entities;
using PayLink.Modules.PaymentProcessing.Domain.Enums;
using PayLink.Modules.PaymentProcessing.Domain.Exceptions;

namespace PayLink.Modules.PaymentProcessing.Domain.States;

public sealed class UnknownState : PaymentStateBase
{
    public static readonly UnknownState Instance = new();

    private UnknownState()
    {
    }

    public override PaymentState State => PaymentState.Unknown;

    public override bool CanTransitionTo(PaymentState targetState) =>
        targetState is PaymentState.Completed or PaymentState.Failed;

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

    public override void Refund(Payment payment, DateTimeOffset changedAtUtc, string reason, Guid? actorId, string actorType) =>
        throw new InvalidPaymentTransitionException(
            PaymentState.Unknown,
            PaymentState.Refunded,
            "Payments in Unknown state can never be auto-refunded directly; confirm failure first (Unknown -> Failed -> Refunded).");
}
