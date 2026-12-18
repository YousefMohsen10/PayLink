using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PayLink.BuildingBlocks.Application.Contracts.BillerCatalog;
using PayLink.Modules.BillerCatalog.Application.Abstractions;
using PayLink.Modules.BillerCatalog.Application.Services;
using PayLink.Modules.BillerCatalog.Infrastructure.Persistence.Repositories;

namespace PayLink.Modules.BillerCatalog.Infrastructure.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBillerCatalogPersistence(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<BillerCatalogDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IBillerCatalogRepository, EfBillerCatalogRepository>();
        services.AddScoped<IBillerCatalog, BillerCatalogService>();
        services.AddScoped<BillerCatalogService>();
        services.AddScoped<BillerCatalogAdministrationService>();
        return services;
    }
}
