using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace PayLink.Modules.AccountsWallet.Infrastructure.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAccountsWalletPersistence(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<AccountsWalletDbContext>(options => options.UseSqlServer(connectionString));
        return services;
    }
}
