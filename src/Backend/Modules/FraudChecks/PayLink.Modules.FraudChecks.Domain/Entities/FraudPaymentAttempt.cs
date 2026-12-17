using PayLink.Modules.FraudChecks.Domain.Enums;

namespace PayLink.Modules.FraudChecks.Domain.Entities;

public sealed class FraudPaymentAttempt
{
    public Guid AttemptId { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid? PaymentId { get; private set; }
    public decimal BillAmount { get; private set; }
    public FraudAttemptStatus Status { get; private set; }
    public DateTimeOffset AttemptedAtUtc { get; private set; }

    private FraudPaymentAttempt()
    {
    }

    public FraudPaymentAttempt(
        Guid accountId,
        decimal billAmount,
        FraudAttemptStatus status,
        DateTimeOffset attemptedAtUtc,
        Guid? paymentId = null)
    {
        AttemptId = Guid.NewGuid();
        AccountId = accountId;
        PaymentId = paymentId;
        BillAmount = decimal.Round(billAmount, 2, MidpointRounding.AwayFromZero);
        Status = status;
        AttemptedAtUtc = attemptedAtUtc;
    }

    public void AttachPayment(Guid paymentId)
    {
        PaymentId = paymentId;
    }

    public void ReleaseDailyQuota()
    {
        Status = FraudAttemptStatus.Released;
    }
}
