namespace PayLink.Modules.PaymentProcessing.Domain.Exceptions;

public sealed class PaymentDomainException(string errorCode, string message) : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
}
