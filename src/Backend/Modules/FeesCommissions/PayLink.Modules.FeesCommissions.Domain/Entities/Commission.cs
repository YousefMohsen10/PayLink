using PayLink.Modules.FeesCommissions.Domain.Enums;

namespace PayLink.Modules.FeesCommissions.Domain.Entities;

public sealed class Commission
{
    public const decimal DefaultAgentCommissionRate = 0.40m;

    public Guid CommissionId { get; private set; }
    public Guid PaymentId { get; private set; }
    public Guid AgentAccountId { get; private set; }
    public Guid? LedgerEntryId { get; private set; }
    public decimal CommissionRate { get; private set; }
    public decimal Amount { get; private set; }
    public string CurrencyCode { get; private set; } = "EGP";
    public CommissionStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? PaidAtUtc { get; private set; }

    private Commission()
    {
    }

    public static decimal CalculateAmount(decimal effectiveServiceFee, decimal commissionRate = DefaultAgentCommissionRate)
        => throw new NotImplementedException();

    public static Commission CreateForCompletedPayment(
        Guid paymentId,
        Guid agentAccountId,
        decimal effectiveServiceFee,
        DateTimeOffset createdAtUtc,
        decimal commissionRate = DefaultAgentCommissionRate)
        => throw new NotImplementedException();

    public void MarkPaid(Guid ledgerEntryId, DateTimeOffset paidAtUtc) => throw new NotImplementedException();

    public void Cancel() => throw new NotImplementedException();
}
