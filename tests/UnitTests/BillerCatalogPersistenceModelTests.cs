using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using PayLink.Modules.BillerCatalog.Domain.Entities;
using PayLink.Modules.BillerCatalog.Infrastructure.Persistence;
using Xunit;

namespace PayLink.UnitTests;

public sealed class BillerCatalogPersistenceModelTests
{
    [Fact]
    public void Biller_service_money_fields_use_exact_decimal_precision()
    {
        using var context = CreateContext();
        var service = context.Model.FindEntityType(typeof(BillerService))!;

        Assert.Equal("decimal(18,2)", service.FindProperty(nameof(BillerService.MinimumAmount))!.GetColumnType());
        Assert.Equal("decimal(18,2)", service.FindProperty(nameof(BillerService.MaximumAmount))!.GetColumnType());
    }

    [Fact]
    public void Biller_code_and_service_code_are_uniquely_scoped()
    {
        using var context = CreateContext();
        var biller = context.Model.FindEntityType(typeof(Biller))!;
        var service = context.Model.FindEntityType(typeof(BillerService))!;
        var requiredField = context.Model.FindEntityType(typeof(BillerRequiredField))!;

        Assert.NotNull(biller.FindProperty(nameof(Biller.IntegrationType)));
        Assert.NotNull(biller.FindProperty(nameof(Biller.AdapterKey)));
        Assert.NotNull(service.FindProperty(nameof(BillerService.SupportsInquiry)));
        Assert.NotNull(requiredField.FindProperty(nameof(BillerRequiredField.DataType)));
        Assert.NotNull(requiredField.FindProperty(nameof(BillerRequiredField.ValidationRegex)));

        Assert.Contains(biller.GetIndexes(), index => index.IsUnique && index.Properties.Single().Name == nameof(Biller.BillerCode));
        Assert.Contains(service.GetIndexes(), index => index.IsUnique && index.Properties.Select(property => property.Name).SequenceEqual([nameof(BillerService.BillerId), nameof(BillerService.ServiceCode)]));
    }

    private static BillerCatalogDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BillerCatalogDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True")
            .Options;

        return new BillerCatalogDbContext(options);
    }
}
