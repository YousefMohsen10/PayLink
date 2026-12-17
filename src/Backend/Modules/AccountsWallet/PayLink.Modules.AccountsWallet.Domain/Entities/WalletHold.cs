namespace PayLink.Modules.AccountsWallet.Domain.Entities;

public sealed class WalletHold
{
    private WalletHold() { }

    public WalletHold(Guid walletHoldId, Guid walletId, Guid paymentId, decimal amount, DateTime createdAtUtc, string currencyCode = "EGP")
    {
        WalletHoldId = walletHoldId;
        WalletId = walletId;
        PaymentId = paymentId;
        Amount = amount;
        CurrencyCode = currencyCode;
        Status = WalletHoldStatus.Active;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid WalletHoldId { get; private set; }
    public Guid WalletId { get; private set; }
    public Guid PaymentId { get; private set; }
    public decimal Amount { get; private set; }
    public string CurrencyCode { get; private set; } = "EGP";
    public WalletHoldStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? ResolvedAtUtc { get; private set; }
    public DateTime? CapturedAtUtc { get; private set; }
    public Wallet Wallet { get; private set; } = null!;
}

public enum WalletHoldStatus { Active, Captured, Released }
