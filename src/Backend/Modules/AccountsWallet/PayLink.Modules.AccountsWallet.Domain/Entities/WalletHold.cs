namespace PayLink.Modules.AccountsWallet.Domain.Entities;

public sealed class WalletHold
{
    private WalletHold() { }

    public WalletHold(Guid walletHoldId, Guid walletId, Guid paymentId, decimal amount, DateTime createdAtUtc)
    {
        WalletHoldId = walletHoldId;
        WalletId = walletId;
        PaymentId = paymentId;
        Amount = amount;
        Status = WalletHoldStatus.Active;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid WalletHoldId { get; private set; }
    public Guid WalletId { get; private set; }
    public Guid PaymentId { get; private set; }
    public decimal Amount { get; private set; }
    public WalletHoldStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? ResolvedAtUtc { get; private set; }
    public Wallet Wallet { get; private set; } = null!;
}

public enum WalletHoldStatus { Active, Captured, Released }
