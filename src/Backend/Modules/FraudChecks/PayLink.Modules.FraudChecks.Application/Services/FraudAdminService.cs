using System.Text.Json;
using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.FraudChecks.Application.Abstractions;
using PayLink.Modules.FraudChecks.Application.DTOs;
using PayLink.Modules.FraudChecks.Domain.Entities;

namespace PayLink.Modules.FraudChecks.Application.Services;

/// <summary>
/// Admin runtime configuration of fraud limits (FR-24) and Support manual account block/unblock (FR-21).
/// </summary>
public sealed class FraudAdminService(
    IFraudRepository repository,
    IDateTimeProvider dateTimeProvider,
    IAuditLogger? auditLogger = null)
{
    public async Task<FraudConfigurationDto> GetCurrentConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var config = await repository.GetOrCreateConfigurationAsync(dateTimeProvider.UtcNow, cancellationToken);
        return MapConfig(config);
    }

    public async Task<FraudConfigurationDto> UpdateFraudLimitsAsync(
        UpdateFraudLimitsRequest request,
        Guid actorId,
        string actorRole,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var nowUtc = dateTimeProvider.UtcNow;
        var config = await repository.GetOrCreateConfigurationAsync(nowUtc, cancellationToken);
        var beforeJson = JsonSerializer.Serialize(MapConfig(config));

        config.Update(
            request.BasicDailyLimit,
            request.VerifiedDailyLimit,
            request.MinSinglePayment,
            request.MaxSinglePayment,
            request.VelocityMaxAttempts,
            request.VelocityWindowSeconds,
            request.VelocityBlockMinutes,
            actorId == Guid.Empty ? null : actorId,
            nowUtc);

        await repository.SaveConfigurationAsync(config, cancellationToken);

        var afterDto = MapConfig(config);
        if (auditLogger is not null)
        {
            await auditLogger.LogAsync(
                new AuditEntry(
                    actorId == Guid.Empty ? null : actorId,
                    string.IsNullOrWhiteSpace(actorRole) ? "Admin" : actorRole,
                    "UpdateFraudLimits",
                    "FraudConfiguration",
                    config.FraudConfigId.ToString(),
                    beforeJson,
                    JsonSerializer.Serialize(new { request.Reason, Configuration = afterDto }),
                    nowUtc),
                cancellationToken);
        }

        return afterDto;
    }

    public async Task<AccountBlockStatusDto> SetManualBlockStatusAsync(
        Guid accountId,
        AccountBlockRequest request,
        Guid actorId,
        string actorRole,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var nowUtc = dateTimeProvider.UtcNow;
        var state = await repository.GetOrCreateAccountStateAsync(accountId, nowUtc, cancellationToken);
        var beforeJson = JsonSerializer.Serialize(MapState(state));

        if (request.IsBlocked)
        {
            state.BlockManually(request.Reason, nowUtc);
        }
        else
        {
            state.UnblockManually(request.Reason, nowUtc);
        }

        await repository.SaveAccountStateAsync(state, cancellationToken);

        var afterDto = MapState(state);
        if (auditLogger is not null)
        {
            await auditLogger.LogAsync(
                new AuditEntry(
                    actorId == Guid.Empty ? null : actorId,
                    string.IsNullOrWhiteSpace(actorRole) ? "Support" : actorRole,
                    request.IsBlocked ? "AccountManuallyBlocked" : "AccountManuallyUnblocked",
                    "Account",
                    accountId.ToString(),
                    beforeJson,
                    JsonSerializer.Serialize(new { request.Reason, State = afterDto }),
                    nowUtc),
                cancellationToken);
        }

        return afterDto;
    }

    private static FraudConfigurationDto MapConfig(FraudConfiguration c) =>
        new(
            c.FraudConfigId,
            c.BasicDailyLimit,
            c.VerifiedDailyLimit,
            c.MinSinglePayment,
            c.MaxSinglePayment,
            c.VelocityMaxAttempts,
            c.VelocityWindowSeconds,
            c.VelocityBlockMinutes,
            c.UpdatedByAccountId,
            c.UpdatedAtUtc);

    private static AccountBlockStatusDto MapState(AccountBlockState s) =>
        new(
            s.AccountId,
            s.VerificationTier,
            s.IsManuallyBlocked,
            s.ManualBlockReason,
            s.VelocityBlockedUntilUtc,
            s.VelocityBlockReason,
            s.UpdatedAtUtc);
}
