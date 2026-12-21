using Microsoft.EntityFrameworkCore;
using PayLink.Modules.FraudChecks.Application.Abstractions;
using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.Enums;

namespace PayLink.Modules.FraudChecks.Infrastructure.Persistence.Repositories;

public sealed class EfFraudRepository(FraudChecksDbContext dbContext) : IFraudRepository
{
    public async Task<FraudConfiguration> GetOrCreateConfigurationAsync(
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        var config = await dbContext.FraudConfigurations
            .OrderByDescending(c => c.UpdatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (config is not null)
        {
            return config;
        }

        config = FraudConfiguration.CreateDefault(nowUtc);
        await dbContext.FraudConfigurations.AddAsync(config, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return config;
    }

    public async Task SaveConfigurationAsync(FraudConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var exists = await dbContext.FraudConfigurations
            .AnyAsync(c => c.FraudConfigId == configuration.FraudConfigId, cancellationToken);

        if (!exists)
        {
            await dbContext.FraudConfigurations.AddAsync(configuration, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<AccountBlockState> GetOrCreateAccountStateAsync(
        Guid accountId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        var state = await dbContext.AccountBlockStates
            .FirstOrDefaultAsync(s => s.AccountId == accountId, cancellationToken);

        if (state is not null)
        {
            return state;
        }

        state = new AccountBlockState(accountId, nowUtc);
        await dbContext.AccountBlockStates.AddAsync(state, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return state;
    }

    public async Task SaveAccountStateAsync(AccountBlockState state, CancellationToken cancellationToken = default)
    {
        var exists = await dbContext.AccountBlockStates
            .AnyAsync(s => s.AccountId == state.AccountId, cancellationToken);

        if (!exists)
        {
            await dbContext.AccountBlockStates.AddAsync(state, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<decimal> GetDailyActiveBillTotalAsync(
        Guid accountId,
        DateTimeOffset cairoDayStartUtc,
        DateTimeOffset cairoDayEndUtcExclusive,
        CancellationToken cancellationToken = default)
    {
        var sum = await dbContext.FraudPaymentAttempts
            .AsNoTracking()
            .Where(a => a.AccountId == accountId
                        && a.Status == FraudAttemptStatus.Active
                        && a.AttemptedAtUtc >= cairoDayStartUtc
                        && a.AttemptedAtUtc < cairoDayEndUtcExclusive)
            .Select(a => (decimal?)a.BillAmount)
            .SumAsync(cancellationToken);

        return sum ?? 0.00m;
    }

    public Task<int> CountAttemptsSinceAsync(
        Guid accountId,
        DateTimeOffset windowStartUtc,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default) =>
        dbContext.FraudPaymentAttempts
            .AsNoTracking()
            .CountAsync(
                a => a.AccountId == accountId
                     && a.AttemptedAtUtc >= windowStartUtc
                     && a.AttemptedAtUtc <= nowUtc,
                cancellationToken);

    public async Task AddAttemptAsync(FraudPaymentAttempt attempt, CancellationToken cancellationToken = default)
    {
        await dbContext.FraudPaymentAttempts.AddAsync(attempt, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ReleaseDailyQuotaForPaymentAsync(Guid paymentId, CancellationToken cancellationToken = default)
    {
        var attempts = await dbContext.FraudPaymentAttempts
            .Where(a => a.PaymentId == paymentId && a.Status == FraudAttemptStatus.Active)
            .ToListAsync(cancellationToken);

        if (attempts.Count == 0)
        {
            return;
        }

        foreach (var attempt in attempts)
        {
            attempt.ReleaseDailyQuota();
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
