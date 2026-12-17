namespace PayLink.Modules.BillerIntegration.Domain.Entities;

public sealed class BillerTransaction
{
    private readonly List<BillerRetrySchedule> _retrySchedules = [];

    private BillerTransaction() { }

    public BillerTransaction(
        Guid billerTransactionId,
        string paymentReference,
        string billerCode,
        string serviceCode,
        string adapterKey,
        decimal billAmount,
        DateTime createdAtUtc,
        string currencyCode = "EGP")
    {
        BillerTransactionId = billerTransactionId;
        PaymentReference = paymentReference;
        BillerCode = billerCode;
        ServiceCode = serviceCode;
        AdapterKey = adapterKey;
        BillAmount = billAmount;
        CurrencyCode = currencyCode;
        Status = BillerTransactionStatus.Pending;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid BillerTransactionId { get; private set; }
    public string PaymentReference { get; private set; } = null!;
    public string BillerCode { get; private set; } = null!;
    public string ServiceCode { get; private set; } = null!;
    public string AdapterKey { get; private set; } = null!;
    public decimal BillAmount { get; private set; }
    public string CurrencyCode { get; private set; } = "EGP";
    public BillerTransactionStatus Status { get; private set; }
    public string? BillerReference { get; private set; }
    public bool ExternalAckReceived { get; private set; }
    public int RetryCount { get; private set; }
    public DateTime? NextRetryAtUtc { get; private set; }
    public string? LastError { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public IReadOnlyCollection<BillerRetrySchedule> RetrySchedules => _retrySchedules;
}

public enum BillerTransactionStatus { Pending, Accepted, Completed, Failed, Unknown }
