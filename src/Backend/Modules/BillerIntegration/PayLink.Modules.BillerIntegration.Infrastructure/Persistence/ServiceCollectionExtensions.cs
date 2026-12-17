using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace PayLink.Modules.BillerIntegration.Infrastructure.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBillerIntegrationPersistence(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<BillerIntegrationDbContext>(options => options.UseSqlServer(connectionString));
        return services;
    }
}
