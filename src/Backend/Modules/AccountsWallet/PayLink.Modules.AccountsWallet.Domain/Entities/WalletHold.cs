namespace PayLink.Modules.AccountsWallet.Domain.Entities;

public sealed class WalletHold
{
    private WalletHold() { }

    public WalletHold(Guid walletHoldId, Guid walletId, Guid paymentId, decimal amount, DateTime createdAtUtc, string currencyCode = "EGP")
    {
        Ensure.NotEmpty(walletHoldId, nameof(walletHoldId));
        Ensure.NotEmpty(walletId, nameof(walletId));
        Ensure.NotEmpty(paymentId, nameof(paymentId));
        Ensure.Positive(amount, nameof(amount));
        Ensure.NotBlank(currencyCode, nameof(currencyCode));

        WalletHoldId = walletHoldId;
        WalletId = walletId;
        PaymentId = paymentId;
        Amount = amount;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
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

    public void MarkCaptured(DateTime utcNow)
    {
        if (Status != WalletHoldStatus.Active)
        {
            throw new Exceptions.AccountsWalletDomainException("INVALID_HOLD_STATE", $"Cannot capture hold in state '{Status}'.");
        }

        Status = WalletHoldStatus.Captured;
        CapturedAtUtc = utcNow;
        ResolvedAtUtc = utcNow;
    }

    public void MarkReleased(DateTime utcNow)
    {
        if (Status != WalletHoldStatus.Active)
        {
            throw new Exceptions.AccountsWalletDomainException("INVALID_HOLD_STATE", $"Cannot release hold in state '{Status}'.");
        }

        Status = WalletHoldStatus.Released;
        ResolvedAtUtc = utcNow;
    }
}

public enum WalletHoldStatus { Active, Captured, Released }
