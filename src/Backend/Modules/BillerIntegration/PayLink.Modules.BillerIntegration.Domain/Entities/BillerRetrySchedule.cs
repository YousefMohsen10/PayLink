namespace PayLink.Modules.BillerIntegration.Domain.Entities;

public sealed class BillerRetrySchedule
{
    private BillerRetrySchedule() { }

    public BillerRetrySchedule(
        Guid billerRetryScheduleId,
        Guid billerTransactionId,
        string paymentReference,
        int attemptNumber,
        string commandType,
        DateTime scheduledAtUtc)
    {
        BillerRetryScheduleId = billerRetryScheduleId;
        BillerTransactionId = billerTransactionId;
        PaymentReference = paymentReference;
        AttemptNumber = attemptNumber;
        CommandType = commandType;
        ScheduledAtUtc = scheduledAtUtc;
        Outcome = BillerRetryOutcome.Pending;
    }

    public Guid BillerRetryScheduleId { get; private set; }
    public Guid BillerTransactionId { get; private set; }
    public string PaymentReference { get; private set; } = null!;
    public int AttemptNumber { get; private set; }
    public string CommandType { get; private set; } = null!;
    public DateTime ScheduledAtUtc { get; private set; }
    public DateTime? ExecutedAtUtc { get; private set; }
    public BillerRetryOutcome Outcome { get; private set; }
    public string? ErrorMessage { get; private set; }
    public BillerTransaction BillerTransaction { get; private set; } = null!;

    public void Complete(BillerRetryOutcome outcome, DateTime executedAtUtc, string? errorMessage = null)
    {
        if (Outcome != BillerRetryOutcome.Pending)
        {
            throw new InvalidOperationException("A retry schedule can only be completed once.");
        }

        Outcome = outcome;
        ExecutedAtUtc = executedAtUtc;
        ErrorMessage = string.IsNullOrWhiteSpace(errorMessage) ? null : errorMessage.Trim();
    }
}

public enum BillerRetryOutcome { Pending, Completed, Failed, StillUnknown, Cancelled }
