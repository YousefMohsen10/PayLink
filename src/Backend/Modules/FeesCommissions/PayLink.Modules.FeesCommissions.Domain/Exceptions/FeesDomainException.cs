namespace PayLink.Modules.FeesCommissions.Domain.Exceptions;

public sealed class FeesDomainException(string errorCode, string message) : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
}
