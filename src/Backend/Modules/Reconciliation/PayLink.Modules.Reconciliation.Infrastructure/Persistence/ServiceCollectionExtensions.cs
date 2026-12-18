using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Application;

namespace PayLink.Modules.Reconciliation.Infrastructure.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddReconciliationPersistence(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        services.AddDbContext<ReconciliationDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IReconciliationStore, ReconciliationReportStore>();
        services.AddSingleton<ISettlementFileParser, SettlementFileParser>();
        services.AddScoped<ReconciliationService>();
        services.AddScoped<ISettlementProcessor, ReconciliationSettlementProcessor>();
        services.TryAddSingleton<TimeProvider>(TimeProvider.System);
        return services;
    }
}
