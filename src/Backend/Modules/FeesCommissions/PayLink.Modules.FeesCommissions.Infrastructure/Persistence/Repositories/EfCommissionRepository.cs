using Microsoft.EntityFrameworkCore;
using PayLink.Modules.FeesCommissions.Application.Abstractions;
using PayLink.Modules.FeesCommissions.Domain.Entities;

namespace PayLink.Modules.FeesCommissions.Infrastructure.Persistence.Repositories;

public sealed class EfCommissionRepository(FeesCommissionsDbContext dbContext) : ICommissionRepository
{
    public Task<Commission?> GetByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default) =>
        dbContext.Commissions.FirstOrDefaultAsync(c => c.PaymentId == paymentId, cancellationToken);

    public async Task AddAsync(Commission commission, CancellationToken cancellationToken = default) =>
        await dbContext.Commissions.AddAsync(commission, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
