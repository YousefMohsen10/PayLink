using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Infrastructure.Time;
using PayLink.Modules.BillerIntegration.Application.Abstractions;
using PayLink.Modules.BillerIntegration.Application.Services;
using PayLink.Modules.BillerIntegration.Infrastructure.Adapters;
using PayLink.Modules.BillerIntegration.Infrastructure.Persistence.Repositories;

namespace PayLink.Modules.BillerIntegration.Infrastructure.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBillerIntegrationPersistence(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<BillerIntegrationDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IBillerIntegrationRepository, EfBillerIntegrationRepository>();
        return services;
    }

    public static IServiceCollection AddBillerIntegrationModule(this IServiceCollection services, IConfiguration configuration, string connectionString)
    {
        services.AddBillerIntegrationPersistence(connectionString);
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        var callbackOptions = new TopUpNetCallbackOptions
        {
            SigningSecret = configuration[$"{TopUpNetCallbackOptions.SectionName}:SigningSecret"] ?? new TopUpNetCallbackOptions().SigningSecret
        };
        services.AddSingleton(callbackOptions);

        var adapterOptions = new BillerAdapterOptions
        {
            ElectroCoBaseUrl = configuration[$"{BillerAdapterOptions.SectionName}:ElectroCoBaseUrl"] ?? new BillerAdapterOptions().ElectroCoBaseUrl,
            ElectroCoVersion = configuration[$"{BillerAdapterOptions.SectionName}:ElectroCoVersion"] ?? "v1",
            ElectroCoV2SigningSecret = configuration[$"{BillerAdapterOptions.SectionName}:ElectroCoV2SigningSecret"] ?? new BillerAdapterOptions().ElectroCoV2SigningSecret,
            AquaCoBaseUrl = configuration[$"{BillerAdapterOptions.SectionName}:AquaCoBaseUrl"] ?? new BillerAdapterOptions().AquaCoBaseUrl,
            TopUpNetBaseUrl = configuration[$"{BillerAdapterOptions.SectionName}:TopUpNetBaseUrl"] ?? new BillerAdapterOptions().TopUpNetBaseUrl,
            TimeoutSeconds = int.TryParse(configuration[$"{BillerAdapterOptions.SectionName}:TimeoutSeconds"], out var seconds) ? seconds : 10
        };
        var timeout = TimeSpan.FromSeconds(adapterOptions.TimeoutSeconds > 0 ? adapterOptions.TimeoutSeconds : 10);
        if (string.Equals(adapterOptions.ElectroCoVersion, "v2", StringComparison.OrdinalIgnoreCase))
        {
            var electroV2Client = CreatePooledHttpClient(adapterOptions.ElectroCoBaseUrl, timeout);
            services.AddSingleton<IBillerAdapter>(new ElectroCoV2Adapter(electroV2Client, adapterOptions.ElectroCoV2SigningSecret));
        }
        else
        {
            var electroClient = CreatePooledHttpClient(adapterOptions.ElectroCoBaseUrl, timeout);
            services.AddSingleton<IBillerAdapter>(new ElectroCoAdapter(electroClient));
        }

        var aquaClient = CreatePooledHttpClient(adapterOptions.AquaCoBaseUrl, timeout);
        var topUpClient = CreatePooledHttpClient(adapterOptions.TopUpNetBaseUrl, timeout);
        services.AddSingleton<IBillerAdapter>(new AquaCoAdapter(aquaClient));
        services.AddSingleton<IBillerAdapter>(new TopUpNetAdapter(topUpClient));
        services.AddScoped<IBillerGateway, BillerGatewayService>();
        services.AddScoped<BillerRetryService>();
        services.AddScoped<TopUpNetCallbackService>();
        return services;
    }

    private static HttpClient CreatePooledHttpClient(string baseUrl, TimeSpan timeout)
    {
        var handler = new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(1),
            MaxConnectionsPerServer = 64
        };

        return new HttpClient(handler, disposeHandler: true)
        {
            BaseAddress = new Uri(baseUrl),
            Timeout = timeout
        };
    }
}
