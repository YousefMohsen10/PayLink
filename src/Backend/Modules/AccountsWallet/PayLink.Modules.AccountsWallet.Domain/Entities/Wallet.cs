namespace PayLink.Modules.AccountsWallet.Domain.Entities;

public sealed class Wallet
{
    private readonly List<LedgerEntry> _ledgerEntries = [];
    private readonly List<WalletHold> _holds = [];

    private Wallet() { }

    public Wallet(Guid walletId, Guid accountId, DateTime createdAtUtc, string currencyCode = "EGP")
    {
        Ensure.NotEmpty(walletId, nameof(walletId));
        Ensure.NotEmpty(accountId, nameof(accountId));
        Ensure.NotBlank(currencyCode, nameof(currencyCode));

        WalletId = walletId;
        AccountId = accountId;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        Status = WalletStatus.Active;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid WalletId { get; private set; }
    public Guid AccountId { get; private set; }
    public string CurrencyCode { get; private set; } = "EGP";
    public WalletStatus Status { get; private set; }
    public byte[] RowVersion { get; private set; } = null!;
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public Account Account { get; private set; } = null!;
    public IReadOnlyCollection<LedgerEntry> LedgerEntries => _ledgerEntries;
    public IReadOnlyCollection<WalletHold> Holds => _holds;
}

public enum WalletStatus { Active, Frozen, Closed }
