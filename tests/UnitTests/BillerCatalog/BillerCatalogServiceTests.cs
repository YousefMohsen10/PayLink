using PayLink.BuildingBlocks.Application.Contracts.BillerCatalog;
using PayLink.Modules.BillerCatalog.Application.Abstractions;
using PayLink.Modules.BillerCatalog.Application.Services;
using PayLink.Modules.BillerCatalog.Domain.Entities;
using Xunit;

namespace PayLink.UnitTests.BillerCatalog;

public sealed class BillerCatalogServiceTests
{
    [Fact]
    public async Task ValidateInputsAsync_reports_required_fields_and_amount_bounds()
    {
        var service = new BillerService(Guid.NewGuid(), Guid.NewGuid(), "PREPAID", "Prepaid", null, 10m, 500m, true, DateTime.UtcNow);
        service.AddRequiredField(new BillerRequiredField(Guid.NewGuid(), service.BillerServiceId, "mobileNumber", "Mobile number", "string", true, null, 1));
        var sut = new BillerCatalogService(new StubRepository(service));

        var result = await sut.ValidateInputsAsync("vodafone", "prepaid", new Dictionary<string, string>
        {
            ["amount"] = "501"
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Code == "AMOUNT_OUT_OF_RANGE");
        Assert.Contains(result.Errors, error => error.Field == "mobileNumber" && error.Code == "REQUIRED");
    }

    [Fact]
    public async Task ValidateInputsAsync_rejects_inactive_or_unknown_services()
    {
        var sut = new BillerCatalogService(new StubRepository(null));

        var result = await sut.ValidateInputsAsync("unknown", "service", new Dictionary<string, string>());

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Code == "SERVICE_NOT_FOUND");
    }

    private sealed class StubRepository(BillerService? service) : IBillerCatalogRepository
    {
        public Task<BillerService?> GetServiceAsync(string billerCode, string serviceCode, bool activeOnly, CancellationToken cancellationToken = default) => Task.FromResult(service);
        public Task<IReadOnlyList<Biller>> GetBillersAsync(bool activeOnly, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Biller>>([]);
        public Task<IReadOnlyList<BillerService>> GetServicesAsync(string billerCode, bool activeOnly, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<BillerService>>([]);
        public Task<Biller?> GetBillerAsync(Guid billerId, CancellationToken cancellationToken = default) => Task.FromResult<Biller?>(null);
        public Task<BillerService?> GetServiceAsync(Guid serviceId, CancellationToken cancellationToken = default) => Task.FromResult<BillerService?>(null);
        public Task AddBillerAsync(Biller biller, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddServiceAsync(BillerService billerService, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddRequiredFieldsAsync(IEnumerable<BillerRequiredField> fields, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void RemoveBiller(Biller biller) { }
        public void RemoveService(BillerService billerService) { }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
