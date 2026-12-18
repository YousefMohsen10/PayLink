using PayLink.Modules.PaymentProcessing.Domain.Enums;

namespace PayLink.Modules.PaymentProcessing.Domain.Exceptions;

public sealed class InvalidPaymentTransitionException(PaymentState currentState, PaymentState attemptedState, string? detail = null)
    : Exception(detail ?? $"Illegal payment state transition from '{currentState}' to '{attemptedState}'.")
{
    public string ErrorCode => "INVALID_PAYMENT_TRANSITION";
    public PaymentState CurrentState { get; } = currentState;
    public PaymentState AttemptedState { get; } = attemptedState;
}
