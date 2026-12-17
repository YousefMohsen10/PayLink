using PayLink.Modules.PaymentProcessing.Domain.Enums;

namespace PayLink.Modules.PaymentProcessing.Domain.States;

public static class PaymentStateRegistry
{
    public static IPaymentState From(PaymentState state) =>
        state switch
        {
            PaymentState.Initiated => InitiatedState.Instance,
            PaymentState.FundsHeld => FundsHeldState.Instance,
            PaymentState.Rejected => RejectedState.Instance,
            PaymentState.SentToBiller => SentToBillerState.Instance,
            PaymentState.Completed => CompletedState.Instance,
            PaymentState.Failed => FailedState.Instance,
            PaymentState.Unknown => UnknownState.Instance,
            PaymentState.Refunded => RefundedState.Instance,
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Unsupported payment state.")
        };
}
