using System.Text;
using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Messaging.Abstractions;
using RabbitMQ.Client;

namespace Locora.BuildingBlocks.Messaging.RabbitMQ;

internal sealed class RabbitMqEventBus(
    RabbitMqConnectionManager connectionManager,
    RabbitMqOptions options,
    IEventSerializer serializer) : IEventBus, IAsyncDisposable
{
    private IChannel? _channel;

    public async Task PublishAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        IChannel channel = await GetChannelAsync(cancellationToken).ConfigureAwait(false);

        BasicProperties properties = new()
        {
            MessageId = integrationEvent.EventId.ToString(),
            CorrelationId = integrationEvent.CorrelationId,
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            Type = integrationEvent.EventType,
            Timestamp = new AmqpTimestamp(integrationEvent.OccurredAt.ToUnixTimeSeconds()),
        };

        byte[] body = Encoding.UTF8.GetBytes(serializer.Serialize(integrationEvent));

        await channel.BasicPublishAsync(
            exchange: options.Exchange,
            routingKey: integrationEvent.EventType,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        IConnection connection = await connectionManager.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        _channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken).ConfigureAwait(false);

        await _channel.ExchangeDeclareAsync(
            exchange: options.Exchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        await _channel.ExchangeDeclareAsync(
            exchange: MessagingTopology.DeadLetterExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return _channel;
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            await _channel.CloseAsync().ConfigureAwait(false);
            await _channel.DisposeAsync().ConfigureAwait(false);
        }
    }
}
