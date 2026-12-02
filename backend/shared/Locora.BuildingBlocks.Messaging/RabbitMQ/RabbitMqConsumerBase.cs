using System.Text;
using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Messaging.Abstractions;
using Locora.BuildingBlocks.Messaging.Inbox;
using Locora.SharedKernel.Abstractions.Correlation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Locora.BuildingBlocks.Messaging.RabbitMQ;

/// <summary>
/// Declares one durable queue bound to the shared topic exchange and runs the matching
/// handler inside an idempotency guard.
/// </summary>
public abstract class RabbitMqConsumerBase : IAsyncDisposable
{
    private readonly RabbitMqConnectionManager _connectionManager;
    private readonly RabbitMqOptions _options;
    private readonly ILoggerFactory _loggerFactory;
    private IChannel? _channel;

    protected RabbitMqConsumerBase(
        RabbitMqConnectionManager connectionManager,
        RabbitMqOptions options,
        IServiceProvider serviceProvider,
        ILoggerFactory loggerFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionManager);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(loggerFactory);

        _connectionManager = connectionManager;
        _options = options;
        _loggerFactory = loggerFactory;
        Services = serviceProvider;
    }

    /// <summary>Service provider for resolving the consumer's own dependencies.</summary>
    protected IServiceProvider Services { get; }

    protected abstract string QueueName { get; }

    protected abstract Type EventType { get; }

    /// <summary>Routing keys to bind. Defaults to the single event type's key.</summary>
    protected virtual string[] RoutingKeys
    {
        get
        {
            var probe = (IIntegrationEvent)Activator.CreateInstance(EventType)!;
            return [probe.EventType];
        }
    }

    protected abstract Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken);

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        IConnection connection = await _connectionManager.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        _channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken).ConfigureAwait(false);

        await _channel.BasicQosAsync(0, _options.PrefetchCount, global: false, cancellationToken).ConfigureAwait(false);

        await _channel.ExchangeDeclareAsync(
            _options.Exchange, ExchangeType.Topic, durable: true, autoDelete: false,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        await _channel.ExchangeDeclareAsync(
            MessagingTopology.DeadLetterExchange, ExchangeType.Topic, durable: true, autoDelete: false,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        await _channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = MessagingTopology.DeadLetterExchange,
            },
            cancellationToken: cancellationToken).ConfigureAwait(false);

        foreach (string routingKey in RoutingKeys)
        {
            await _channel.QueueBindAsync(
                queue: QueueName,
                exchange: _options.Exchange,
                routingKey: routingKey,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        AsyncEventingBasicConsumer consumer = new(_channel);
        consumer.ReceivedAsync += (_, args) => OnDeliveredAsync(args, cancellationToken);

        await _channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        _loggerFactory.CreateLogger(GetType().FullName!).LogInformation("Consumer {Queue} bound to {Exchange}", QueueName, _options.Exchange);
    }

    private async Task OnDeliveredAsync(BasicDeliverEventArgs args, CancellationToken cancellationToken)
    {
        if (_channel is null)
        {
            return;
        }

        IEventSerializer serializer = Services.GetRequiredService<IEventSerializer>();
        ICorrelationContext correlation = Services.GetRequiredService<ICorrelationContext>();
        InboxGuard guard = Services.GetRequiredService<InboxGuard>();

        long startedAt = Environment.TickCount64;

        try
        {
            string eventType = args.BasicProperties.Type ?? string.Empty;
            string payload = Encoding.UTF8.GetString(args.Body.Span);

            IIntegrationEvent integrationEvent = serializer.Deserialize(payload, eventType);

            correlation.Set(
                string.IsNullOrWhiteSpace(args.BasicProperties.CorrelationId)
                    ? integrationEvent.EventId.ToString()
                    : args.BasicProperties.CorrelationId,
                args.BasicProperties.MessageId);

            await guard.ExecuteAsync(integrationEvent, ct => HandleAsync(integrationEvent, ct), cancellationToken)
                .ConfigureAwait(false);

            await _channel.BasicAckAsync(args.DeliveryTag, multiple: false, cancellationToken).ConfigureAwait(false);

            _loggerFactory.CreateLogger(GetType().FullName!).LogInformation(
                "Consumed {EventType} {EventId} in {ElapsedMs}ms",
                eventType, integrationEvent.EventId, Environment.TickCount64 - startedAt);
        }
        catch (Exception exception)
        {
            // Do not requeue: hot-looping a failing message blocks the queue. The broker
            // routes it to the dead-letter exchange instead.
            await _channel.BasicNackAsync(args.DeliveryTag, multiple: false, requeue: false, cancellationToken)
                .ConfigureAwait(false);

            _loggerFactory.CreateLogger(GetType().FullName!).LogError(
                exception,
                "Failed to consume message from {Queue}; routed to dead-letter exchange",
                QueueName);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is null)
        {
            return;
        }

        // Shutdown order is not guaranteed: the connection manager may already have torn the
        // channel down. Disposing a dead channel must not throw, or StopHost kills the service.
        try
        {
            await _channel.CloseAsync().ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is ObjectDisposedException or InvalidOperationException)
        {
            // Already closed; nothing to do.
        }

        try
        {
            await _channel.DisposeAsync().ConfigureAwait(false);
        }
        catch (ObjectDisposedException)
        {
            // Already disposed.
        }
    }
}
