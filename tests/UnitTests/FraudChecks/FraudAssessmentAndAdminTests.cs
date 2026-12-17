using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using PayLink.Api.Endpoints;
using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.BuildingBlocks.Application.Contracts.Fraud;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.FraudChecks.Application.Abstractions;
using PayLink.Modules.FraudChecks.Application.DTOs;
using PayLink.Modules.FraudChecks.Application.Services;
using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.Enums;
using Xunit;

namespace PayLink.UnitTests.FraudChecks;

public sealed class FraudAssessmentAndAdminTests
{
    private static readonly DateTimeOffset BaseUtc = new(2026, 12, 17, 16, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Sixth_attempt_within_60_seconds_triggers_10_minute_block_and_audit_log()
    {
        var repo = new InMemoryFraudRepository(BaseUtc);
        var audit = new RecordingAuditLogger();
        var service = new FraudAssessmentService(repo, auditLogger: audit);
        var accountId = Guid.NewGuid();

        for (var i = 0; i < 5; i++)
        {
            var approved = await service.EvaluateAsync(new FraudAssessmentRequest(accountId, 100.00m, BaseUtc.AddSeconds(i * 5)));
            Assert.True(approved.IsApproved);
        }

        // 6th attempt within 60s triggers VELOCITY_LIMIT_EXCEEDED and 10-minute automatic block
        var sixth = await service.EvaluateAsync(new FraudAssessmentRequest(accountId, 100.00m, BaseUtc.AddSeconds(30)));
        Assert.False(sixth.IsApproved);
        Assert.Equal("VELOCITY_LIMIT_EXCEEDED", sixth.ReasonCode);

        var auditEntry = Assert.Single(audit.Entries);
        Assert.Equal("AccountVelocityBlocked", auditEntry.Action);
        Assert.Equal("SYSTEM", auditEntry.ActorRole);

        // 7th attempt 2 minutes later is blocked immediately by AccountBlockedRule
        var seventh = await service.EvaluateAsync(new FraudAssessmentRequest(accountId, 100.00m, BaseUtc.AddMinutes(2)));
        Assert.False(seventh.IsApproved);
        Assert.Equal("ACCOUNT_BLOCKED", seventh.ReasonCode);

        // After 10 minutes from the 6th attempt (BaseUtc + 30s + 10m), attempts are allowed again
        var afterExpiry = await service.EvaluateAsync(new FraudAssessmentRequest(accountId, 100.00m, BaseUtc.AddMinutes(11)));
        Assert.True(afterExpiry.IsApproved);
    }

    [Fact]
    public async Task Admin_runtime_fraud_limit_update_applies_immediately_and_writes_audit_log()
    {
        var repo = new InMemoryFraudRepository(BaseUtc);
        var clock = new FixedClock(BaseUtc);
        var audit = new RecordingAuditLogger();
        var admin = new FraudAdminService(repo, clock, audit);
        var assessment = new FraudAssessmentService(repo);
        var accountId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        // Update Basic daily limit to 1,000.00 EGP at runtime
        await admin.UpdateFraudLimitsAsync(
            new UpdateFraudLimitsRequest(1000.00m, 20000.00m, 10.00m, 5000.00m, 5, 60, 10, "Temporary tightening"),
            adminId,
            "Admin");

        var belowNewMin = await assessment.EvaluateAsync(new FraudAssessmentRequest(accountId, 8.00m, BaseUtc));
        Assert.False(belowNewMin.IsApproved);
        Assert.Equal("BELOW_MIN_SINGLE_PAYMENT", belowNewMin.ReasonCode);

        var overNewDaily = await assessment.EvaluateAsync(new FraudAssessmentRequest(accountId, 1200.00m, BaseUtc));
        Assert.False(overNewDaily.IsApproved);
        Assert.Equal("DAILY_LIMIT_EXCEEDED", overNewDaily.ReasonCode);

        Assert.Single(audit.Entries, e => e.Action == "UpdateFraudLimits" && e.ActorId == adminId);
    }

    [Fact]
    public async Task Support_manual_block_and_unblock_enforce_roles_and_mandatory_reason()
    {
        var repo = new InMemoryFraudRepository(BaseUtc);
        var clock = new FixedClock(BaseUtc);
        var audit = new RecordingAuditLogger();
        var admin = new FraudAdminService(repo, clock, audit);
        var assessment = new FraudAssessmentService(repo);
        var targetAccountId = Guid.NewGuid();

        // Customer cannot call support block endpoint
        var customerCtx = CreateHttpContext(Guid.NewGuid(), "Customer");
        var forbidden = await FraudEndpoints.SetAccountBlockAsync(
            targetAccountId, customerCtx, new AccountBlockRequest(true, "Fraud"), admin, CancellationToken.None);
        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<StatusCodeHttpResult>(forbidden).StatusCode);

        // Support missing reason gets 400 Bad Request
        var supportId = Guid.NewGuid();
        var supportCtx = CreateHttpContext(supportId, "Support");
        var missingReason = await FraudEndpoints.SetAccountBlockAsync(
            targetAccountId, supportCtx, new AccountBlockRequest(true, "  "), admin, CancellationToken.None);
        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ProblemHttpResult>(missingReason).StatusCode);

        // Support blocks account
        var blockedRes = await FraudEndpoints.SetAccountBlockAsync(
            targetAccountId, supportCtx, new AccountBlockRequest(true, "Suspected account takeover"), admin, CancellationToken.None);
        var blockedOk = Assert.IsType<Ok<AccountBlockStatusDto>>(blockedRes);
        Assert.True(blockedOk.Value!.IsManuallyBlocked);

        var rejectedPayment = await assessment.EvaluateAsync(new FraudAssessmentRequest(targetAccountId, 100.00m, BaseUtc));
        Assert.False(rejectedPayment.IsApproved);
        Assert.Equal("ACCOUNT_BLOCKED", rejectedPayment.ReasonCode);

        // Support unblocks account
        var unblockedRes = await FraudEndpoints.SetAccountBlockAsync(
            targetAccountId, supportCtx, new AccountBlockRequest(false, "Customer identity verified"), admin, CancellationToken.None);
        var unblockedOk = Assert.IsType<Ok<AccountBlockStatusDto>>(unblockedRes);
        Assert.False(unblockedOk.Value!.IsManuallyBlocked);

        var allowedAfterUnblock = await assessment.EvaluateAsync(new FraudAssessmentRequest(targetAccountId, 100.00m, BaseUtc.AddSeconds(5)));
        Assert.True(allowedAfterUnblock.IsApproved);

        Assert.Equal(2, audit.Entries.Count);
        Assert.Equal("AccountManuallyBlocked", audit.Entries[0].Action);
        Assert.Equal("AccountManuallyUnblocked", audit.Entries[1].Action);
    }

    [Fact]
    public async Task Fraud_limits_endpoint_enforces_admin_role_and_validates_bounds()
    {
        var repo = new InMemoryFraudRepository(BaseUtc);
        var admin = new FraudAdminService(repo, new FixedClock(BaseUtc));

        var supportCtx = CreateHttpContext(Guid.NewGuid(), "Support");
        var forbidden = await FraudEndpoints.UpdateFraudLimitsAsync(
            supportCtx,
            new UpdateFraudLimitsRequest(5000m, 30000m, 5m, 10000m, 5, 60, 10),
            admin,
            CancellationToken.None);
        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<StatusCodeHttpResult>(forbidden).StatusCode);

        var adminCtx = CreateHttpContext(Guid.NewGuid(), "Admin");
        var badBounds = await FraudEndpoints.UpdateFraudLimitsAsync(
            adminCtx,
            new UpdateFraudLimitsRequest(5000m, 30000m, 500m, 100m, 5, 60, 10), // min > max
            admin,
            CancellationToken.None);
        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ProblemHttpResult>(badBounds).StatusCode);
    }

    private static DefaultHttpContext CreateHttpContext(Guid userId, string role)
    {
        var ctx = new DefaultHttpContext();
        ctx.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        ], "TestAuth"));
        return ctx;
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private sealed class RecordingAuditLogger : IAuditLogger
    {
        public List<AuditEntry> Entries { get; } = [];

        public Task LogAsync(AuditEntry entry, CancellationToken cancellationToken = default)
        {
            Entries.Add(entry);
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryFraudRepository(DateTimeOffset createdAtUtc) : IFraudRepository
    {
        private FraudConfiguration _config = FraudConfiguration.CreateDefault(createdAtUtc);
        private readonly Dictionary<Guid, AccountBlockState> _states = [];
        private readonly List<FraudPaymentAttempt> _attempts = [];

        public Task<FraudConfiguration> GetOrCreateConfigurationAsync(DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(_config);

        public Task SaveConfigurationAsync(FraudConfiguration configuration, CancellationToken cancellationToken = default)
        {
            _config = configuration;
            return Task.CompletedTask;
        }

        public Task<AccountBlockState> GetOrCreateAccountStateAsync(Guid accountId, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
        {
            if (!_states.TryGetValue(accountId, out var state))
            {
                state = new AccountBlockState(accountId, nowUtc);
                _states[accountId] = state;
            }

            return Task.FromResult(state);
        }

        public Task SaveAccountStateAsync(AccountBlockState state, CancellationToken cancellationToken = default)
        {
            _states[state.AccountId] = state;
            return Task.CompletedTask;
        }

        public Task<decimal> GetDailyActiveBillTotalAsync(
            Guid accountId,
            DateTimeOffset cairoDayStartUtc,
            DateTimeOffset cairoDayEndUtcExclusive,
            CancellationToken cancellationToken = default)
        {
            var sum = _attempts
                .Where(a => a.AccountId == accountId
                            && a.Status == FraudAttemptStatus.Active
                            && a.AttemptedAtUtc >= cairoDayStartUtc
                            && a.AttemptedAtUtc < cairoDayEndUtcExclusive)
                .Sum(a => a.BillAmount);

            return Task.FromResult(sum);
        }

        public Task<int> CountAttemptsSinceAsync(
            Guid accountId,
            DateTimeOffset windowStartUtc,
            DateTimeOffset nowUtc,
            CancellationToken cancellationToken = default)
        {
            var count = _attempts.Count(a => a.AccountId == accountId
                                             && a.AttemptedAtUtc >= windowStartUtc
                                             && a.AttemptedAtUtc <= nowUtc);
            return Task.FromResult(count);
        }

        public Task AddAttemptAsync(FraudPaymentAttempt attempt, CancellationToken cancellationToken = default)
        {
            _attempts.Add(attempt);
            return Task.CompletedTask;
        }

        public Task ReleaseDailyQuotaForPaymentAsync(Guid paymentId, CancellationToken cancellationToken = default)
        {
            foreach (var attempt in _attempts.Where(a => a.PaymentId == paymentId))
            {
                attempt.ReleaseDailyQuota();
            }

            return Task.CompletedTask;
        }
    }
}
