using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PayLink.BuildingBlocks.Application.Contracts.Events;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace PayLink.BuildingBlocks.Infrastructure.Events;

public sealed class RabbitMqIntegrationEventConsumer(
    string queueName,
    RabbitMqConnectionProvider connections,
    IOptions<RabbitMqEventOptions> options,
    IServiceScopeFactory scopeFactory,
    ILogger<RabbitMqIntegrationEventConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var connection = await connections.GetConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(true, true, null, null), stoppingToken);
        var deadRoutingKey = $"{queueName}.dead";
        await channel.ExchangeDeclareAsync(options.Value.Exchange, ExchangeType.Topic, durable: true, cancellationToken: stoppingToken);
        await channel.ExchangeDeclareAsync(options.Value.DeadLetterExchange, ExchangeType.Direct, durable: true, cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(deadRoutingKey, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await channel.QueueBindAsync(deadRoutingKey, options.Value.DeadLetterExchange, deadRoutingKey, cancellationToken: stoppingToken);
        var queueArguments = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = options.Value.DeadLetterExchange,
            ["x-dead-letter-routing-key"] = deadRoutingKey
        };
        await channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false,
            arguments: queueArguments, cancellationToken: stoppingToken);
        foreach (var eventType in DiscoverEventTypes())
            await channel.QueueBindAsync(queueName, options.Value.Exchange, eventType.FullName!, cancellationToken: stoppingToken);

        await channel.BasicQosAsync(0, 1, global: false, cancellationToken: stoppingToken);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            var body = delivery.Body.ToArray();
            var typeName = delivery.BasicProperties.Type;
            try
            {
                var eventType = typeName is null ? null : Type.GetType(typeName, throwOnError: false);
                if (eventType is null || !typeof(IIntegrationEvent).IsAssignableFrom(eventType))
                    throw new InvalidDataException($"Unknown integration event type '{typeName}'.");
                var integrationEvent = (IIntegrationEvent?)JsonSerializer.Deserialize(body, eventType)
                    ?? throw new InvalidDataException($"Integration event '{typeName}' has an empty payload.");
                await DispatchAsync(integrationEvent, stoppingToken);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, cancellationToken: CancellationToken.None);
            }
            catch (Exception exception)
            {
                if (typeName is null || Type.GetType(typeName, throwOnError: false) is null)
                {
                    logger.LogError(exception, "Dead-lettering message {MessageId} with unknown event type {EventType} on {Queue}",
                        delivery.BasicProperties.MessageId, typeName, queueName);
                    await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                    return;
                }
                var retry = ReadRetryCount(delivery.BasicProperties.Headers) + 1;
                if (retry >= 3)
                {
                    logger.LogError(exception, "Dead-lettering {EventType} message {MessageId} after {Attempts} attempts on {Queue}",
                        typeName, delivery.BasicProperties.MessageId, retry, queueName);
                    await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                    return;
                }

                logger.LogWarning(exception, "Retrying {EventType} message {MessageId}, attempt {Attempt} on {Queue}",
                    typeName, delivery.BasicProperties.MessageId, retry + 1, queueName);
                await Task.Delay(TimeSpan.FromSeconds(retry), stoppingToken);
                var properties = new BasicProperties
                {
                    ContentType = delivery.BasicProperties.ContentType,
                    ContentEncoding = delivery.BasicProperties.ContentEncoding,
                    Type = typeName,
                    MessageId = delivery.BasicProperties.MessageId,
                    Timestamp = delivery.BasicProperties.Timestamp,
                    DeliveryMode = DeliveryModes.Persistent,
                    Headers = new Dictionary<string, object?>(delivery.BasicProperties.Headers ?? new Dictionary<string, object?>())
                    {
                        ["x-paylink-retry-count"] = retry
                    }
                };
                await channel.BasicPublishAsync(options.Value.Exchange, BodyRoutingKey(typeName!), mandatory: true,
                    basicProperties: properties, body, cancellationToken: stoppingToken);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
        };
        await channel.BasicConsumeAsync(queueName, autoAck: false, consumer, cancellationToken: stoppingToken);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }

    private async Task DispatchAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var handlers = scope.ServiceProvider.GetServices<IIntegrationEventHandler>()
            .Where(handler => handler.CanHandle(integrationEvent)).ToArray();
        if (handlers.Length == 0) throw new InvalidOperationException($"No handler is registered for {integrationEvent.GetType().FullName}.");
        foreach (var handler in handlers)
            await handler.HandleAsync(integrationEvent, cancellationToken);
    }

    private static IReadOnlyList<Type> DiscoverEventTypes()
        => AppDomain.CurrentDomain.GetAssemblies().Where(assembly => !assembly.IsDynamic)
            .SelectMany(GetTypes).Where(type => !type.IsAbstract && typeof(IIntegrationEvent).IsAssignableFrom(type)).ToArray();

    private static IEnumerable<Type> GetTypes(Assembly assembly)
    {
        try { return assembly.GetTypes(); }
        catch (ReflectionTypeLoadException exception) { return exception.Types.OfType<Type>(); }
    }

    private static int ReadRetryCount(IDictionary<string, object?>? headers)
    {
        if (headers is null || !headers.TryGetValue("x-paylink-retry-count", out var value)) return 0;
        return value switch { int number => number, long number => (int)number, byte[] bytes when int.TryParse(System.Text.Encoding.UTF8.GetString(bytes), out var number) => number, _ => 0 };
    }

    private static string BodyRoutingKey(string eventTypeName)
    {
        var type = Type.GetType(eventTypeName, throwOnError: true)!;
        return type.FullName!;
    }
}
