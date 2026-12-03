using System.Text;
using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Order;
using Locora.BuildingBlocks.Messaging.Abstractions;
using Locora.BuildingBlocks.Messaging.Outbox;
using Locora.BuildingBlocks.Messaging.Persistence;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Locora.BuildingBlocks.Messaging.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Xunit;

namespace Locora.Messaging.Tests;

[Collection(BrokerCollection.Name)]
public sealed class RabbitMqBrokerTests(BrokerFixture fixture)
{
    private readonly BrokerFixture _fixture = fixture;

    [Fact]
    public async Task Publisher_publishes_to_the_topic_exchange_with_the_event_type_as_routing_key()
    {
        await using ServiceProvider provider = BrokerTestSetup
            .BuildServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString())
            .BuildServiceProvider();
        IEventBus bus = provider.GetRequiredService<IEventBus>();
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        string exactQueue = $"test.{Guid.NewGuid():N}.exact";
        string wildcardQueue = $"test.{Guid.NewGuid():N}.wildcard";
        await using (IChannel setup = await connection.CreateChannelAsync())
        {
            await setup.ExchangeDeclareAsync(
                options.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
            await setup.QueueDeclareAsync(exactQueue, durable: false, exclusive: true, autoDelete: true);
            await setup.QueueBindAsync(exactQueue, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced);
            await setup.QueueDeclareAsync(wildcardQueue, durable: false, exclusive: true, autoDelete: true);
            await setup.QueueBindAsync(wildcardQueue, options.Exchange, "order.#");
        }

        var integrationEvent = new OrderPlacedIntegrationEvent
        {
            OrderId = Guid.NewGuid(),
            TotalAmount = 27.99m,
            CorrelationId = "corr-pub",
        };
        await bus.PublishAsync(integrationEvent);

        BasicGetResult? exact = await BrokerTestSetup.ConsumeOneAsync(connection, exactQueue, TimeSpan.FromSeconds(10));
        Assert.NotNull(exact);
        Assert.Equal(MessagingTopology.RoutingKeys.OrderPlaced, exact.RoutingKey);
        Assert.Equal("order.placed", exact.BasicProperties.Type);
        Assert.Equal(integrationEvent.EventId.ToString(), exact.BasicProperties.MessageId);
        Assert.Equal("corr-pub", exact.BasicProperties.CorrelationId);
        Assert.Equal("application/json", exact.BasicProperties.ContentType);
        Assert.Equal(DeliveryModes.Persistent, exact.BasicProperties.DeliveryMode);

        OrderPlacedIntegrationEvent typed = Assert.IsType<OrderPlacedIntegrationEvent>(
            serializer.Deserialize(Encoding.UTF8.GetString(exact.Body.Span), exact.BasicProperties.Type!));
        Assert.Equal(integrationEvent.OrderId, typed.OrderId);
        Assert.Equal(27.99m, typed.TotalAmount);

        // A wildcard binding also matched, proving the exchange routes as a topic exchange.
        BasicGetResult? wildcard = await BrokerTestSetup.ConsumeOneAsync(connection, wildcardQueue, TimeSpan.FromSeconds(10));
        Assert.NotNull(wildcard);
    }

    [Fact]
    public async Task Consumer_deserializes_delivered_events_and_records_correlation()
    {
        await using ServiceProvider provider = BrokerTestSetup
            .BuildServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString())
            .BuildServiceProvider();
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        string queue = $"test.{Guid.NewGuid():N}.consumer";
        var consumer = new RecordingConsumer(
            provider.GetRequiredService<RabbitMqConnectionManager>(),
            options,
            provider,
            provider.GetRequiredService<ILoggerFactory>(),
            queue);
        await consumer.StartAsync(default);
        try
        {
            var integrationEvent = new OrderPlacedIntegrationEvent
            {
                OrderId = Guid.NewGuid(),
                CorrelationId = "corr-cons",
            };
            await BrokerTestSetup.PublishRawAsync(
                connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
                serializer.Serialize(integrationEvent),
                integrationEvent.EventId.ToString(), "corr-cons");

            await BrokerTestSetup.WaitForAsync(
                () => Task.FromResult(consumer.Handled.Count == 1),
                TimeSpan.FromSeconds(10));

            ObservedDelivery observed = Assert.Single(consumer.Handled);
            OrderPlacedIntegrationEvent typed = Assert.IsType<OrderPlacedIntegrationEvent>(observed.Event);
            Assert.Equal(integrationEvent.OrderId, typed.OrderId);
            Assert.Equal("corr-cons", observed.CorrelationId);

            // The AMQP MessageId becomes the causation id for anything the handler emits.
            Assert.Equal(integrationEvent.EventId.ToString(), observed.CausationId);
        }
        finally
        {
            await consumer.DisposeAsync();
        }
    }

    [Fact]
    public async Task Consumer_ignores_duplicate_deliveries_of_the_same_event()
    {
        await using ServiceProvider provider = BrokerTestSetup
            .BuildServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString())
            .BuildServiceProvider();
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        string queue = $"test.{Guid.NewGuid():N}.dedup";
        var consumer = new RecordingConsumer(
            provider.GetRequiredService<RabbitMqConnectionManager>(),
            options,
            provider,
            provider.GetRequiredService<ILoggerFactory>(),
            queue);
        await consumer.StartAsync(default);
        try
        {
            var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid() };
            string payload = serializer.Serialize(integrationEvent);
            string messageId = integrationEvent.EventId.ToString();

            await BrokerTestSetup.PublishRawAsync(
                connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced, payload, messageId, messageId);
            await BrokerTestSetup.WaitForAsync(
                () => Task.FromResult(consumer.Handled.Count == 1),
                TimeSpan.FromSeconds(10));

            // The same event id delivered again must not run the handler a second time.
            await BrokerTestSetup.PublishRawAsync(
                connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced, payload, messageId, messageId);
            await Task.Delay(TimeSpan.FromSeconds(1));

            Assert.Single(consumer.Handled);
        }
        finally
        {
            await consumer.DisposeAsync();
        }
    }

    [Fact]
    public async Task Failing_consumer_routes_its_message_to_the_dead_letter_exchange()
    {
        await using ServiceProvider provider = BrokerTestSetup
            .BuildServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString())
            .BuildServiceProvider();
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        string queue = $"test.{Guid.NewGuid():N}.failing";
        var consumer = new FailingConsumer(
            provider.GetRequiredService<RabbitMqConnectionManager>(),
            options,
            provider,
            provider.GetRequiredService<ILoggerFactory>(),
            queue);
        await consumer.StartAsync(default);
        try
        {
            // The dead-letter exchange reuses the original routing key.
            string deadQueue = $"test.{Guid.NewGuid():N}.dead";
            await using (IChannel setup = await connection.CreateChannelAsync())
            {
                await setup.QueueDeclareAsync(deadQueue, durable: true, exclusive: false, autoDelete: false);
                await setup.QueueBindAsync(deadQueue, MessagingTopology.DeadLetterExchange, "order.placed");
            }

            var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid() };
            await BrokerTestSetup.PublishRawAsync(
                connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
                serializer.Serialize(integrationEvent),
                integrationEvent.EventId.ToString(), "corr-dlx");

            BasicGetResult? dead = await BrokerTestSetup.ConsumeOneAsync(connection, deadQueue, TimeSpan.FromSeconds(10));

            Assert.NotNull(dead);
            Assert.Equal("order.placed", dead.RoutingKey);
            Assert.Equal(integrationEvent.EventId.ToString(), dead.BasicProperties.MessageId);
        }
        finally
        {
            await consumer.DisposeAsync();
        }
    }

    [Fact]
    public async Task One_consumers_failure_does_not_block_another_consumers_delivery()
    {
        // Independent providers mirror real services: separate inbox databases, so one
        // consumer's processed event id never short-circuits the other's guard.
        ServiceCollection failingServices = BrokerTestSetup
            .BuildServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString());
        ServiceCollection recordingServices = BrokerTestSetup
            .BuildServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString());
        await using ServiceProvider failingProvider = failingServices.BuildServiceProvider();
        await using ServiceProvider recordingProvider = recordingServices.BuildServiceProvider();

        RabbitMqOptions options = failingProvider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        // Two independent subscriptions to the same routing key mirror how one event fans
        // out to e.g. the catalog and the order ownership consumers.
        string failingQueue = $"test.{Guid.NewGuid():N}.fanout.failing";
        string recordingQueue = $"test.{Guid.NewGuid():N}.fanout.recording";
        string deadQueue = $"test.{Guid.NewGuid():N}.fanout.dead";

        IConnection connection =
            await failingProvider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        var failing = new FailingConsumer(
            failingProvider.GetRequiredService<RabbitMqConnectionManager>(),
            options,
            failingProvider,
            failingProvider.GetRequiredService<ILoggerFactory>(),
            failingQueue);
        var recording = new RecordingConsumer(
            recordingProvider.GetRequiredService<RabbitMqConnectionManager>(),
            options,
            recordingProvider,
            recordingProvider.GetRequiredService<ILoggerFactory>(),
            recordingQueue);
        await failing.StartAsync(default);
        await recording.StartAsync(default);
        try
        {
            await using (IChannel setup = await connection.CreateChannelAsync())
            {
                await setup.QueueDeclareAsync(deadQueue, durable: true, exclusive: false, autoDelete: false);
                await setup.QueueBindAsync(deadQueue, MessagingTopology.DeadLetterExchange, "order.placed");
            }

            var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid() };
            await BrokerTestSetup.PublishRawAsync(
                connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
                serializer.Serialize(integrationEvent),
                integrationEvent.EventId.ToString(), "corr-fanout");

            await BrokerTestSetup.WaitForAsync(
                () => Task.FromResult(recording.Handled.Count == 1),
                TimeSpan.FromSeconds(10));

            BasicGetResult? dead = await BrokerTestSetup.ConsumeOneAsync(connection, deadQueue, TimeSpan.FromSeconds(10));
            Assert.NotNull(dead);
            Assert.Equal(integrationEvent.EventId.ToString(), dead.BasicProperties.MessageId);
        }
        finally
        {
            await failing.DisposeAsync();
            await recording.DisposeAsync();
        }
    }
}
