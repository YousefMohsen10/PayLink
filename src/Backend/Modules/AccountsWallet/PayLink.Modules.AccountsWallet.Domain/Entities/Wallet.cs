namespace PayLink.Modules.AccountsWallet.Domain.Entities;

public sealed class Wallet
{
    private readonly List<LedgerEntry> _ledgerEntries = [];
    private readonly List<WalletHold> _holds = [];

    private Wallet() { }

    public Wallet(Guid walletId, Guid accountId, DateTime createdAtUtc)
    {
        WalletId = walletId;
        AccountId = accountId;
        Status = WalletStatus.Active;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid WalletId { get; private set; }
    public Guid AccountId { get; private set; }
    public WalletStatus Status { get; private set; }
    public byte[] RowVersion { get; private set; } = null!;
    public DateTime CreatedAtUtc { get; private set; }
    public Account Account { get; private set; } = null!;
    public IReadOnlyCollection<LedgerEntry> LedgerEntries => _ledgerEntries;
    public IReadOnlyCollection<WalletHold> Holds => _holds;
}

public enum WalletStatus { Active, Frozen, Closed }
