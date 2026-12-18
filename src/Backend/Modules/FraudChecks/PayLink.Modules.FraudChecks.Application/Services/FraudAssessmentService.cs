using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.BuildingBlocks.Application.Contracts.Fraud;
using PayLink.Modules.FraudChecks.Application.Abstractions;
using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.Enums;
using PayLink.Modules.FraudChecks.Domain.Services;
using PayLink.Modules.FraudChecks.Domain.ValueObjects;

namespace PayLink.Modules.FraudChecks.Application.Services;

/// <summary>
/// Evaluates pre-payment fraud checks via the Chain of Responsibility and enforces automatic velocity blocks (FR-18, FR-19).
/// </summary>
public sealed class FraudAssessmentService(
    IFraudRepository repository,
    FraudRuleEvaluator? evaluator = null,
    IAuditLogger? auditLogger = null) : IFraudAssessment
{
    private readonly FraudRuleEvaluator _evaluator = evaluator ?? new FraudRuleEvaluator();

    public async Task<FraudAssessmentResult> EvaluateAsync(
        FraudAssessmentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var nowUtc = request.RequestedAtUtc;
        var config = await repository.GetOrCreateConfigurationAsync(nowUtc, cancellationToken);
        var accountState = await repository.GetOrCreateAccountStateAsync(request.AccountId, nowUtc, cancellationToken);

        var (cairoStartUtc, cairoEndUtc) = CairoBusinessDay.GetUtcBounds(nowUtc);
        var dailyBillTotal = await repository.GetDailyActiveBillTotalAsync(
            request.AccountId,
            cairoStartUtc,
            cairoEndUtc,
            cancellationToken);

        var velocityWindowStart = nowUtc.AddSeconds(-config.VelocityWindowSeconds);
        var priorAttempts = await repository.CountAttemptsSinceAsync(
            request.AccountId,
            velocityWindowStart,
            nowUtc,
            cancellationToken);

        var context = new FraudEvaluationContext(
            request.AccountId,
            request.BillAmount,
            accountState.VerificationTier,
            accountState.IsManuallyBlocked,
            accountState.ManualBlockReason,
            accountState.VelocityBlockedUntilUtc,
            dailyBillTotal,
            priorAttempts,
            nowUtc);

        var outcome = _evaluator.Evaluate(context, config);

        // Record the attempt so velocity tracking reflects submitted attempts;
        // only approved attempts count toward the daily active bill-amount quota (AM-05).
        var attemptStatus = outcome.IsApproved ? FraudAttemptStatus.Active : FraudAttemptStatus.Released;
        await repository.AddAttemptAsync(
            new FraudPaymentAttempt(request.AccountId, request.BillAmount, attemptStatus, nowUtc),
            cancellationToken);

        if (!outcome.IsApproved && outcome.TriggerVelocityBlock)
        {
            var blockedUntil = nowUtc.AddMinutes(config.VelocityBlockMinutes);
            var reason = $"Velocity threshold exceeded ({config.VelocityMaxAttempts} attempts in {config.VelocityWindowSeconds}s).";
            accountState.ApplyVelocityBlock(blockedUntil, reason, nowUtc);
            await repository.SaveAccountStateAsync(accountState, cancellationToken);

            if (auditLogger is not null)
            {
                await auditLogger.LogAsync(
                    new AuditEntry(
                        request.AccountId,
                        "SYSTEM",
                        "AccountVelocityBlocked",
                        "Account",
                        request.AccountId.ToString(),
                        null,
                        $"{{\"blockedUntilUtc\":\"{blockedUntil:O}\",\"reason\":\"{reason}\"}}",
                        nowUtc),
                    cancellationToken);
            }
        }

        return outcome.IsApproved
            ? FraudAssessmentResult.Approved()
            : new FraudAssessmentResult(false, outcome.ReasonCode, outcome.Message);
    }

    public Task ReleaseDailyQuotaForPaymentAsync(Guid paymentId, CancellationToken cancellationToken = default) =>
        repository.ReleaseDailyQuotaForPaymentAsync(paymentId, cancellationToken);
}
