using Microsoft.Extensions.DependencyInjection;
using PayLink.Modules.AccountsWallet.Infrastructure.Persistence;
using PayLink.Modules.BillerCatalog.Infrastructure.Persistence;
using PayLink.Modules.BillerIntegration.Infrastructure.Persistence;
using Xunit;

namespace PayLink.UnitTests;

public sealed class PersistenceRegistrationTests
{
    private const string TestConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True";

    [Fact]
    public void Accounts_wallet_registration_adds_its_db_context()
    {
        var services = new ServiceCollection();

        services.AddAccountsWalletPersistence(TestConnectionString);

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(AccountsWalletDbContext));
    }

    [Fact]
    public void Biller_catalog_registration_adds_its_db_context()
    {
        var services = new ServiceCollection();

        services.AddBillerCatalogPersistence(TestConnectionString);

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(BillerCatalogDbContext));
    }

    [Fact]
    public void Biller_integration_registration_adds_its_db_context()
    {
        var services = new ServiceCollection();

        services.AddBillerIntegrationPersistence(TestConnectionString);

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(BillerIntegrationDbContext));
    }
}
