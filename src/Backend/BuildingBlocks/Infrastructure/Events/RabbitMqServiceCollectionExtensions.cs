using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using PayLink.BuildingBlocks.Application.Contracts.Events;

namespace PayLink.BuildingBlocks.Infrastructure.Events;

public static class RabbitMqServiceCollectionExtensions
{
    public static IServiceCollection AddRabbitMqIntegrationEvents(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RabbitMqEventOptions>(configuration.GetSection("RabbitMq"));
        services.TryAddSingleton<RabbitMqConnectionProvider>();
        services.RemoveAll<IIntegrationEventPublisher>();
        services.AddSingleton<IIntegrationEventPublisher, RabbitMqIntegrationEventPublisher>();
        return services;
    }

    public static IServiceCollection AddRabbitMqConsumer(this IServiceCollection services, string queueName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queueName);
        services.AddSingleton<IHostedService>(provider => new RabbitMqIntegrationEventConsumer(
            queueName,
            provider.GetRequiredService<RabbitMqConnectionProvider>(),
            provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<RabbitMqEventOptions>>(),
            provider.GetRequiredService<Microsoft.Extensions.DependencyInjection.IServiceScopeFactory>(),
            provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<RabbitMqIntegrationEventConsumer>>()));
        return services;
    }
}
