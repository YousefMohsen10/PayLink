using PayLink.Modules.FraudChecks.Domain.Entities;

namespace PayLink.Modules.FraudChecks.Application.Abstractions;

public interface IFraudRepository
{
    Task<FraudConfiguration> GetOrCreateConfigurationAsync(DateTimeOffset nowUtc, CancellationToken cancellationToken = default);
    Task SaveConfigurationAsync(FraudConfiguration configuration, CancellationToken cancellationToken = default);

    Task<AccountBlockState> GetOrCreateAccountStateAsync(Guid accountId, DateTimeOffset nowUtc, CancellationToken cancellationToken = default);
    Task SaveAccountStateAsync(AccountBlockState state, CancellationToken cancellationToken = default);

    Task<decimal> GetDailyActiveBillTotalAsync(
        Guid accountId,
        DateTimeOffset cairoDayStartUtc,
        DateTimeOffset cairoDayEndUtcExclusive,
        CancellationToken cancellationToken = default);

    Task<int> CountAttemptsSinceAsync(
        Guid accountId,
        DateTimeOffset windowStartUtc,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default);

    Task AddAttemptAsync(FraudPaymentAttempt attempt, CancellationToken cancellationToken = default);
    Task ReleaseDailyQuotaForPaymentAsync(Guid paymentId, CancellationToken cancellationToken = default);
}
