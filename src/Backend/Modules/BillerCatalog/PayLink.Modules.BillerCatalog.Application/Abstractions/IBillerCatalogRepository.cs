using PayLink.Modules.BillerCatalog.Domain.Entities;

namespace PayLink.Modules.BillerCatalog.Application.Abstractions;

public interface IBillerCatalogRepository
{
    Task<BillerService?> GetServiceAsync(string billerCode, string serviceCode, bool activeOnly, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Biller>> GetBillersAsync(bool activeOnly, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BillerService>> GetServicesAsync(string billerCode, bool activeOnly, CancellationToken cancellationToken = default);
    Task<Biller?> GetBillerAsync(Guid billerId, CancellationToken cancellationToken = default);
    Task<BillerService?> GetServiceAsync(Guid serviceId, CancellationToken cancellationToken = default);
    Task AddBillerAsync(Biller biller, CancellationToken cancellationToken = default);
    Task AddServiceAsync(BillerService service, CancellationToken cancellationToken = default);
    Task AddRequiredFieldsAsync(IEnumerable<BillerRequiredField> fields, CancellationToken cancellationToken = default);
    void RemoveBiller(Biller biller);
    void RemoveService(BillerService service);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
