using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.Modules.FeesCommissions.Application.Abstractions;
using PayLink.Modules.FeesCommissions.Domain.Entities;

namespace PayLink.Modules.FeesCommissions.Application.Services;

/// <summary>
/// Records 40% agent commissions strictly upon payment completion (FR-17, AM-02, AM-06).
/// </summary>
public sealed class CommissionSettlementService(
    IFeeRuleRepository feeRuleRepository,
    ICommissionRepository commissionRepository,
    IAuditLogger? auditLogger = null)
{
    public async Task<Commission?> RecordCompletedAgentCommissionAsync(
        Guid paymentId,
        Guid agentAccountId,
        decimal effectiveServiceFee,
        DateTimeOffset completedAtUtc,
        CancellationToken cancellationToken = default)
    {
        var existing = await commissionRepository.GetByPaymentIdAsync(paymentId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var commissionRate = await feeRuleRepository.GetAgentCommissionRateAsync(cancellationToken);
        var calculatedAmount = Commission.CalculateAmount(effectiveServiceFee, commissionRate);

        // AM-06 & FR-17 AC 3: Zero-fee promotion yields 0.00 EGP commission and creates no positive payout entry.
        if (calculatedAmount <= 0m)
        {
            return null;
        }

        var commission = Commission.CreateForCompletedPayment(
            paymentId,
            agentAccountId,
            effectiveServiceFee,
            completedAtUtc,
            commissionRate);

        await commissionRepository.AddAsync(commission, cancellationToken);
        await commissionRepository.SaveChangesAsync(cancellationToken);

        if (auditLogger is not null)
        {
            await auditLogger.LogAsync(
                new AuditEntry(
                    agentAccountId,
                    "SYSTEM",
                    "AgentCommissionRecorded",
                    "Commission",
                    commission.CommissionId.ToString(),
                    null,
                    $"{{\"paymentId\":\"{paymentId}\",\"amount\":{commission.Amount:F2},\"rate\":{commission.CommissionRate:F4}}}",
                    completedAtUtc),
                cancellationToken);
        }

        return commission;
    }
}
