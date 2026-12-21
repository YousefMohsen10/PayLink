using Microsoft.EntityFrameworkCore;
using PayLink.Modules.BillerCatalog.Application.Abstractions;
using PayLink.Modules.BillerCatalog.Domain.Entities;

namespace PayLink.Modules.BillerCatalog.Infrastructure.Persistence.Repositories;

public sealed class EfBillerCatalogRepository(BillerCatalogDbContext dbContext) : IBillerCatalogRepository
{
    public Task<BillerService?> GetServiceAsync(string billerCode, string serviceCode, bool activeOnly, CancellationToken cancellationToken = default)
    {
        var normalizedBiller = billerCode.Trim().ToUpperInvariant();
        var normalizedService = serviceCode.Trim().ToUpperInvariant();
        var query = dbContext.BillerServices
            .AsNoTracking()
            .Include(service => service.Biller)
            .Include(service => service.RequiredFields)
            .Where(service => service.Biller.BillerCode == normalizedBiller
                && service.ServiceCode == normalizedService);

        if (activeOnly)
        {
            query = query.Where(service => service.Status == BillerServiceStatus.Active && service.Biller.Status == BillerStatus.Active);
        }

        return query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Biller>> GetBillersAsync(bool activeOnly, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Billers.AsNoTracking().Include(biller => biller.Services).AsQueryable();
        if (activeOnly)
        {
            query = query.Where(biller => biller.Status == BillerStatus.Active);
        }

        return await query.OrderBy(biller => biller.Name).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BillerService>> GetServicesAsync(string billerCode, bool activeOnly, CancellationToken cancellationToken = default)
    {
        var normalizedBiller = billerCode.Trim().ToUpperInvariant();
        var query = dbContext.BillerServices
            .AsNoTracking()
            .Include(service => service.Biller)
            .Include(service => service.RequiredFields)
            .Where(service => service.Biller.BillerCode == normalizedBiller);
        if (activeOnly)
        {
            query = query.Where(service => service.Status == BillerServiceStatus.Active && service.Biller.Status == BillerStatus.Active);
        }

        return await query.OrderBy(service => service.Name).ToListAsync(cancellationToken);
    }

    public Task<Biller?> GetBillerAsync(Guid billerId, CancellationToken cancellationToken = default)
        => dbContext.Billers.Include(biller => biller.Services).FirstOrDefaultAsync(biller => biller.BillerId == billerId, cancellationToken);

    public Task<BillerService?> GetServiceAsync(Guid serviceId, CancellationToken cancellationToken = default)
        => dbContext.BillerServices.Include(service => service.RequiredFields).Include(service => service.Biller)
            .FirstOrDefaultAsync(service => service.BillerServiceId == serviceId, cancellationToken);

    public async Task AddBillerAsync(Biller biller, CancellationToken cancellationToken = default)
        => await dbContext.Billers.AddAsync(biller, cancellationToken);

    public async Task AddServiceAsync(BillerService service, CancellationToken cancellationToken = default)
        => await dbContext.BillerServices.AddAsync(service, cancellationToken);

    public async Task AddRequiredFieldsAsync(IEnumerable<BillerRequiredField> fields, CancellationToken cancellationToken = default)
        => await dbContext.BillerRequiredFields.AddRangeAsync(fields, cancellationToken);

    public void RemoveBiller(Biller biller) => dbContext.Billers.Remove(biller);

    public void RemoveService(BillerService service) => dbContext.BillerServices.Remove(service);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
