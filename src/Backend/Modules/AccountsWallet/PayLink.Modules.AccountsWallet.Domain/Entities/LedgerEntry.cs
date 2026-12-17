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
        DateTime createdAtUtc,
        string currencyCode = "EGP",
        string description = "",
        Guid? paymentId = null,
        Guid? walletHoldId = null,
        Guid? refundRequestId = null)
    {
        LedgerEntryId = ledgerEntryId;
        WalletId = walletId;
        PaymentId = paymentId;
        WalletHoldId = walletHoldId;
        RefundRequestId = refundRequestId;
        EntryType = entryType;
        Direction = direction;
        Amount = amount;
        CurrencyCode = currencyCode;
        Reference = reference;
        Description = description;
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
    public string CurrencyCode { get; private set; } = "EGP";
    public string Reference { get; private set; } = null!;
    public string Description { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public Wallet Wallet { get; private set; } = null!;
}

public enum LedgerEntryType
{
    CardTopUp,
    AgentCashTopUp,
    PaymentHold,
    PaymentCapture,
    HoldRelease,
    FeeIncome,
    RefundCompensation,
    AgentCommission
}

public enum LedgerDirection { Credit, Debit }
