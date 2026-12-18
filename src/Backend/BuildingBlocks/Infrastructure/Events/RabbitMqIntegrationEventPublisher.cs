using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PayLink.BuildingBlocks.Application.Contracts.Events;
using RabbitMQ.Client;

namespace PayLink.BuildingBlocks.Infrastructure.Events;

public sealed class RabbitMqEventOptions
{
    public string Uri { get; set; } = "amqp://guest:guest@rabbitmq:5672/";
    public string Exchange { get; set; } = "paylink.integration.events";
    public string DeadLetterExchange { get; set; } = "paylink.integration.events.dead";
}

public sealed class RabbitMqConnectionProvider(IOptions<RabbitMqEventOptions> options) : IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;

    public async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken)
    {
        if (_connection is { IsOpen: true }) return _connection;
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_connection is { IsOpen: true }) return _connection;
            if (_connection is not null) await _connection.DisposeAsync();
            var factory = new ConnectionFactory { Uri = new Uri(options.Value.Uri), AutomaticRecoveryEnabled = true };
            _connection = await factory.CreateConnectionAsync(cancellationToken);
            return _connection;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null) await _connection.DisposeAsync();
        _gate.Dispose();
    }
}

public sealed class RabbitMqIntegrationEventPublisher(
    RabbitMqConnectionProvider connections,
    IOptions<RabbitMqEventOptions> options,
    ILogger<RabbitMqIntegrationEventPublisher> logger) : IIntegrationEventPublisher
{
    public async Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : IIntegrationEvent
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);
        var connection = await connections.GetConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(true, true, null, null), cancellationToken);
        await channel.ExchangeDeclareAsync(options.Value.Exchange, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);
        var eventType = integrationEvent.GetType();
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            ContentEncoding = "utf-8",
            Type = eventType.AssemblyQualifiedName,
            MessageId = integrationEvent.EventId.ToString("D"),
            Timestamp = new AmqpTimestamp(integrationEvent.OccurredAtUtc.ToUnixTimeSeconds()),
            DeliveryMode = DeliveryModes.Persistent
        };
        var payload = JsonSerializer.SerializeToUtf8Bytes(integrationEvent, eventType);
        await channel.BasicPublishAsync(options.Value.Exchange, eventType.FullName!, mandatory: true,
            basicProperties: properties, body: payload, cancellationToken: cancellationToken);
        logger.LogInformation("Published integration event {EventType} {EventId}", eventType.Name, integrationEvent.EventId);
    }
}
