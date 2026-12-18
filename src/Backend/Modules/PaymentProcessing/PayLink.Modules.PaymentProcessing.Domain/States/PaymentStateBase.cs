using PayLink.Modules.PaymentProcessing.Domain.Entities;
using PayLink.Modules.PaymentProcessing.Domain.Enums;
using PayLink.Modules.PaymentProcessing.Domain.Exceptions;

namespace PayLink.Modules.PaymentProcessing.Domain.States;

public abstract class PaymentStateBase : IPaymentState
{
    public abstract PaymentState State { get; }
    public virtual bool IsTerminal => false;

    public abstract bool CanTransitionTo(PaymentState targetState);

    public virtual void HoldFunds(Payment payment, DateTimeOffset changedAtUtc, string reason, Guid? actorId, string actorType) =>
        throw new InvalidPaymentTransitionException(State, PaymentState.FundsHeld);

    public virtual void Reject(Payment payment, string reason, DateTimeOffset changedAtUtc, Guid? actorId, string actorType) =>
        throw new InvalidPaymentTransitionException(State, PaymentState.Rejected);

    public virtual void SendToBiller(Payment payment, DateTimeOffset changedAtUtc, string reason, Guid? actorId, string actorType) =>
        throw new InvalidPaymentTransitionException(State, PaymentState.SentToBiller);

    public virtual void Complete(Payment payment, string? billerReference, DateTimeOffset completedAtUtc, string reason, Guid? actorId, string actorType) =>
        throw new InvalidPaymentTransitionException(State, PaymentState.Completed);

    public virtual void Fail(Payment payment, string reason, DateTimeOffset changedAtUtc, Guid? actorId, string actorType) =>
        throw new InvalidPaymentTransitionException(State, PaymentState.Failed);

    public virtual void MarkUnknown(Payment payment, string reason, DateTimeOffset changedAtUtc, Guid? actorId, string actorType) =>
        throw new InvalidPaymentTransitionException(State, PaymentState.Unknown);

    public virtual void Refund(Payment payment, DateTimeOffset changedAtUtc, string reason, Guid? actorId, string actorType) =>
        throw new InvalidPaymentTransitionException(State, PaymentState.Refunded);
}
