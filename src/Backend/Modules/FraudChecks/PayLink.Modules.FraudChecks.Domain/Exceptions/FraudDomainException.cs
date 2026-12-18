namespace PayLink.Modules.FraudChecks.Domain.Exceptions;

public sealed class FraudDomainException(string errorCode, string message) : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
}
