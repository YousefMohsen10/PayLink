using PayLink.Modules.BillerIntegration.Domain.Entities;

namespace PayLink.Modules.BillerIntegration.Application.Abstractions;

public interface IBillerIntegrationRepository
{
    Task<BillerTransaction?> GetTransactionAsync(string paymentReference, CancellationToken cancellationToken = default);
    Task<BillerCallbackLog?> GetCallbackAsync(string billerCode, string paymentReference, string externalCallbackId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BillerRetrySchedule>> GetDueRetriesAsync(DateTime utcNow, CancellationToken cancellationToken = default);
    Task AddTransactionAsync(BillerTransaction transaction, CancellationToken cancellationToken = default);
    Task AddCallbackAsync(BillerCallbackLog callback, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
