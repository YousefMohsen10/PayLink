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

    public void RecordOutcome(BillerTransactionStatus status, string? billerReference, string? error, DateTime utcNow)
    {
        Status = status;
        BillerReference = string.IsNullOrWhiteSpace(billerReference) ? BillerReference : billerReference.Trim();
        LastError = string.IsNullOrWhiteSpace(error) ? null : error.Trim();
        ExternalAckReceived = status is BillerTransactionStatus.Accepted or BillerTransactionStatus.Completed;
        UpdatedAtUtc = utcNow;
    }

    public BillerRetrySchedule ScheduleStatusRetry(int attemptNumber, DateTime scheduledAtUtc)
    {
        if (attemptNumber is < 1 or > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(attemptNumber), "Only retry attempts 1, 2, and 3 are allowed.");
        }

        if (_retrySchedules.Any(schedule => schedule.AttemptNumber == attemptNumber))
        {
            throw new InvalidOperationException($"Retry attempt {attemptNumber} is already scheduled.");
        }

        var schedule = new BillerRetrySchedule(Guid.NewGuid(), BillerTransactionId, PaymentReference, attemptNumber, "StatusRequery", scheduledAtUtc);
        _retrySchedules.Add(schedule);
        RetryCount = Math.Max(RetryCount, attemptNumber);
        NextRetryAtUtc = scheduledAtUtc;
        UpdatedAtUtc = scheduledAtUtc;
        return schedule;
    }

    public void ClearNextRetry(DateTime utcNow)
    {
        NextRetryAtUtc = null;
        UpdatedAtUtc = utcNow;
    }
}

public enum BillerTransactionStatus { Pending, Accepted, Completed, Failed, Unknown }
