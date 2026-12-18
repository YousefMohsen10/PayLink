using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PayLink.Modules.AccountsWallet.Infrastructure.Persistence;
using PayLink.Modules.AccountsWallet.Infrastructure.Security;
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
    public void Accounts_wallet_module_registration_binds_jwt_options()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience",
                ["Jwt:SigningKey"] = "test-signing-key",
                ["Jwt:ExpirationMinutes"] = "30"
            })
            .Build();
        var services = new ServiceCollection();

        services.AddAccountsWalletModule(configuration, TestConnectionString);

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<JwtOptions>>().Value;

        Assert.Equal("test-issuer", options.Issuer);
        Assert.Equal("test-audience", options.Audience);
        Assert.Equal("test-signing-key", options.SigningKey);
        Assert.Equal(30, options.ExpirationMinutes);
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
