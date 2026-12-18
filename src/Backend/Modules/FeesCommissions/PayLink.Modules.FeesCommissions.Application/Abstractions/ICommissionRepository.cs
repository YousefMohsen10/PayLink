using PayLink.Modules.FeesCommissions.Domain.Entities;

namespace PayLink.Modules.FeesCommissions.Application.Abstractions;

public interface ICommissionRepository
{
    Task<Commission?> GetByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default);
    Task AddAsync(Commission commission, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
