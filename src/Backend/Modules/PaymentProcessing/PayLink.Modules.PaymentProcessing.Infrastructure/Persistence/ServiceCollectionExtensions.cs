using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Infrastructure.Time;
using PayLink.Modules.PaymentProcessing.Application.Abstractions;
using PayLink.Modules.PaymentProcessing.Application.Services;
using PayLink.Modules.PaymentProcessing.Infrastructure.Persistence.Repositories;

namespace PayLink.Modules.PaymentProcessing.Infrastructure.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPaymentProcessingPersistence(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<PaymentProcessingDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IPaymentRepository, EfPaymentRepository>();
        return services;
    }

    public static IServiceCollection AddPaymentProcessingModule(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddPaymentProcessingPersistence(connectionString);
        services.TryAddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddScoped<PaymentOrchestratorService>();
        services.AddScoped<PaymentQueryAndRefundService>();
        return services;
    }
}
