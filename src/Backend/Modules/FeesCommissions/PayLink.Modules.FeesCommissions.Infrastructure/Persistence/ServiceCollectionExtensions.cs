using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PayLink.BuildingBlocks.Application.Contracts.Fees;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Infrastructure.Time;
using PayLink.Modules.FeesCommissions.Application.Abstractions;
using PayLink.Modules.FeesCommissions.Application.Services;
using PayLink.Modules.FeesCommissions.Infrastructure.Persistence.Repositories;

namespace PayLink.Modules.FeesCommissions.Infrastructure.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFeesCommissionsPersistence(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<FeesCommissionsDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IFeeRuleRepository, EfFeeRuleRepository>();
        services.AddScoped<ICommissionRepository, EfCommissionRepository>();
        return services;
    }

    public static IServiceCollection AddFeesCommissionsModule(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddFeesCommissionsPersistence(connectionString);
        services.TryAddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddScoped<IFeeCalculator, FeeCalculatorService>();
        services.AddScoped<FeeAdminConfigurationService>();
        services.AddScoped<CommissionSettlementService>();
        return services;
    }
}
