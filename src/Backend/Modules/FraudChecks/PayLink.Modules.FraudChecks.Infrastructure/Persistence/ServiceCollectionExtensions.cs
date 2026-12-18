using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PayLink.BuildingBlocks.Application.Contracts.Fraud;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Infrastructure.Time;
using PayLink.Modules.FraudChecks.Application.Abstractions;
using PayLink.Modules.FraudChecks.Application.Services;
using PayLink.Modules.FraudChecks.Domain.Rules;
using PayLink.Modules.FraudChecks.Domain.Services;
using PayLink.Modules.FraudChecks.Infrastructure.Persistence.Repositories;

namespace PayLink.Modules.FraudChecks.Infrastructure.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFraudChecksPersistence(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<FraudChecksDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IFraudRepository, EfFraudRepository>();
        return services;
    }

    public static IServiceCollection AddFraudChecksModule(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddFraudChecksPersistence(connectionString);
        services.TryAddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.TryAddSingleton(_ => FraudRuleChain.CreateDefault());
        services.TryAddSingleton<FraudRuleEvaluator>();
        services.AddScoped<IFraudAssessment, FraudAssessmentService>();
        services.AddScoped<FraudAdminService>();
        return services;
    }
}
