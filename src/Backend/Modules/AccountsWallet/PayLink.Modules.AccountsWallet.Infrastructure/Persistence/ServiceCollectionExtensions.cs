using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.BuildingBlocks.Infrastructure.Time;
using PayLink.Modules.AccountsWallet.Application.Abstractions;
using PayLink.Modules.AccountsWallet.Application.Services;
using PayLink.Modules.AccountsWallet.Infrastructure.Persistence.Repositories;
using PayLink.Modules.AccountsWallet.Infrastructure.Security;

namespace PayLink.Modules.AccountsWallet.Infrastructure.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAccountsWalletPersistence(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<AccountsWalletDbContext>(options => options.UseSqlServer(connectionString));
        return services;
    }

    public static IServiceCollection AddAccountsWalletModule(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionString)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddAccountsWalletPersistence(connectionString);
        var jwtSection = configuration.GetSection(JwtOptions.SectionName);
        services.Configure<JwtOptions>(options =>
        {
            options.Issuer = jwtSection["Issuer"] ?? options.Issuer;
            options.Audience = jwtSection["Audience"] ?? options.Audience;
            options.SigningKey = jwtSection["SigningKey"] ?? options.SigningKey;
            if (int.TryParse(jwtSection["ExpirationMinutes"], out var expirationMinutes) && expirationMinutes > 0)
            {
                options.ExpirationMinutes = expirationMinutes;
            }
        });
        services.TryAddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IAccountsWalletRepository, EfAccountsWalletRepository>();
        services.AddScoped<IWalletOperations, WalletOperationsService>();
        services.AddScoped<AccountAuthService>();
        services.AddScoped<WalletQueryAndTopUpService>();

        return services;
    }
}
