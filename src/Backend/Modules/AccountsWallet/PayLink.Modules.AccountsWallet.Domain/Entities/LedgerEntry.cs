namespace PayLink.Modules.AccountsWallet.Domain.Entities;

public sealed class LedgerEntry
{
    private LedgerEntry() { }

    public LedgerEntry(
        Guid ledgerEntryId,
        Guid walletId,
        LedgerEntryType entryType,
        LedgerDirection direction,
        decimal amount,
        string reference,
        DateTime createdAtUtc)
    {
        LedgerEntryId = ledgerEntryId;
        WalletId = walletId;
        EntryType = entryType;
        Direction = direction;
        Amount = amount;
        Reference = reference;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid LedgerEntryId { get; private set; }
    public Guid WalletId { get; private set; }
    public Guid? PaymentId { get; private set; }
    public Guid? WalletHoldId { get; private set; }
    public Guid? RefundRequestId { get; private set; }
    public LedgerEntryType EntryType { get; private set; }
    public LedgerDirection Direction { get; private set; }
    public decimal Amount { get; private set; }
    public string Reference { get; private set; } = null!;
    public DateTime CreatedAtUtc { get; private set; }
    public Wallet Wallet { get; private set; } = null!;
}

public enum LedgerEntryType { CardTopUp, AgentCashTopUp, PaymentHold, PaymentCapture, HoldRelease, RefundCompensation, AgentCommission }
public enum LedgerDirection { Credit, Debit }
