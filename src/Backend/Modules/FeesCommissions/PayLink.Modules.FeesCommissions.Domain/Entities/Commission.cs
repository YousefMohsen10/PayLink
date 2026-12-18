using PayLink.Modules.FeesCommissions.Domain.Enums;
using PayLink.Modules.FeesCommissions.Domain.Exceptions;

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
    {
        if (effectiveServiceFee < 0m)
        {
            throw new FeesDomainException("INVALID_FEE_AMOUNT", "Effective service fee cannot be negative.");
        }

        if (commissionRate < 0m || commissionRate > 1m)
        {
            throw new FeesDomainException("INVALID_COMMISSION_RATE", "Commission rate must be between 0 and 1.");
        }

        if (effectiveServiceFee == 0m)
        {
            return 0.00m;
        }

        return decimal.Round(effectiveServiceFee * commissionRate, 2, MidpointRounding.AwayFromZero);
    }

    public static Commission CreateForCompletedPayment(
        Guid paymentId,
        Guid agentAccountId,
        decimal effectiveServiceFee,
        DateTimeOffset createdAtUtc,
        decimal commissionRate = DefaultAgentCommissionRate)
    {
        if (paymentId == Guid.Empty)
        {
            throw new FeesDomainException("INVALID_PAYMENT_ID", "Payment ID is required.");
        }

        if (agentAccountId == Guid.Empty)
        {
            throw new FeesDomainException("INVALID_AGENT_ID", "Agent account ID is required.");
        }

        var amount = CalculateAmount(effectiveServiceFee, commissionRate);

        return new Commission
        {
            CommissionId = Guid.NewGuid(),
            PaymentId = paymentId,
            AgentAccountId = agentAccountId,
            CommissionRate = commissionRate,
            Amount = amount,
            CurrencyCode = "EGP",
            Status = CommissionStatus.Pending,
            CreatedAtUtc = createdAtUtc
        };
    }

    public void MarkPaid(Guid ledgerEntryId, DateTimeOffset paidAtUtc)
    {
        if (ledgerEntryId == Guid.Empty)
        {
            throw new FeesDomainException("INVALID_LEDGER_ENTRY_ID", "Ledger entry ID is required to mark a commission paid.");
        }

        if (Status == CommissionStatus.Cancelled)
        {
            throw new FeesDomainException("INVALID_COMMISSION_STATE", "Cancelled commissions cannot be marked paid.");
        }

        LedgerEntryId = ledgerEntryId;
        PaidAtUtc = paidAtUtc;
        Status = CommissionStatus.Paid;
    }

    public void Cancel()
    {
        if (Status == CommissionStatus.Paid)
        {
            throw new FeesDomainException("INVALID_COMMISSION_STATE", "Paid commissions cannot be cancelled directly.");
        }

        Status = CommissionStatus.Cancelled;
    }
}
