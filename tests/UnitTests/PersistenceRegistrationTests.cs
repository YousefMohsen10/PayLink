using Microsoft.Extensions.DependencyInjection;
using PayLink.Modules.AccountsWallet.Infrastructure.Persistence;
using Xunit;

namespace PayLink.UnitTests;

public sealed class PersistenceRegistrationTests
{
    [Fact]
    public void Accounts_wallet_registration_adds_its_db_context()
    {
        var services = new ServiceCollection();

        services.AddAccountsWalletPersistence("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True");

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(AccountsWalletDbContext));
    }
}
