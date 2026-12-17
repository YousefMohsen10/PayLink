using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PayLink.BuildingBlocks.Application.Contracts.Events;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Infrastructure.Events;
using PayLink.BuildingBlocks.Infrastructure.Time;
using PayLink.Modules.Notifications.Application.Delivery;
using PayLink.Modules.Notifications.Application.Events;
using PayLink.Modules.Notifications.Application.Templates;
using PayLink.Modules.Notifications.Infrastructure.Delivery;

namespace PayLink.Modules.Notifications.Infrastructure.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddNotificationsPersistence(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        services.AddDbContext<NotificationsDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<INotificationRepository, NotificationRepository>();
        return services;
    }

    public static IServiceCollection AddNotificationsModule(
        this IServiceCollection services,
        string connectionString,
        Uri providerEndpoint,
        NotificationTemplates? templates = null)
    {
        services.AddNotificationsPersistence(connectionString);
        ArgumentNullException.ThrowIfNull(providerEndpoint);
        services.TryAddSingleton<HttpClient>();
        services.AddScoped<INotificationProvider>(serviceProvider =>
            new HttpNotificationProvider(serviceProvider.GetRequiredService<HttpClient>(), providerEndpoint));
        services.TryAddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.TryAddSingleton(templates ?? NotificationTemplates.Default);
        services.TryAddSingleton<NotificationTemplateRenderer>();
        services.AddScoped<NotificationDeliveryDispatcher>();
        services.AddScoped<IIntegrationEventHandler, PaymentNotificationObserver>();
        services.TryAddScoped<IIntegrationEventPublisher>(serviceProvider =>
            new InProcessIntegrationEventPublisher(serviceProvider.GetServices<IIntegrationEventHandler>()));
        return services;
    }
}
