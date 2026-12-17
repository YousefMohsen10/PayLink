namespace PayLink.Modules.AccountsWallet.Domain.Exceptions;

public sealed class AccountsWalletDomainException(string errorCode, string message) : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
}
