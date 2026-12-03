using System.Text;
using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Merchant;
using Locora.BuildingBlocks.Contracts.Order;
using Locora.BuildingBlocks.Messaging.Abstractions;
using Locora.BuildingBlocks.Messaging.Inbox;
using Locora.BuildingBlocks.Messaging.Persistence;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Locora.BuildingBlocks.Messaging.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using Xunit;

namespace Locora.Messaging.Tests;

[Collection(BrokerCollection.Name)]
public sealed class ReliabilityTopologyTests(BrokerFixture fixture)
{
    private readonly BrokerFixture _fixture = fixture;

    [Fact]
    public async Task Durable_topology_and_messages_survive_a_broker_restart()
    {
        await using ServiceProvider provider = BrokerTestSetup
            .BuildServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString())
            .BuildServiceProvider();
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        string queue = $"test.{Guid.NewGuid():N}.durable";
        await using (IChannel setup = await connection.CreateChannelAsync())
        {
            await setup.ExchangeDeclareAsync(
                options.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
            await setup.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false);
            await setup.QueueBindAsync(queue, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced);
        }

        var beforeRestart = new OrderPlacedIntegrationEvent
        {
            OrderId = Guid.NewGuid(),
            OrderNumber = "PRE-RESTART",
        };
        await BrokerTestSetup.PublishRawAsync(
            connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
            serializer.Serialize(beforeRestart), beforeRestart.EventId.ToString(), "corr-restart");

        await BrokerTestSetup.WaitForAsync(async () =>
        {
            await using IChannel probe = await connection.CreateChannelAsync();
            QueueDeclareOk passive = await probe.QueueDeclarePassiveAsync(queue);
            return passive.MessageCount == 1;
        }, TimeSpan.FromSeconds(10));

        await _fixture.RestartAsync();

        // A fresh connection with no declarations: everything below must already exist.
        var freshFactory = new ConnectionFactory { Uri = new Uri(_fixture.ConnectionString) };
        await using IConnection fresh = await freshFactory.CreateConnectionAsync();

        var afterRestart = new OrderPlacedIntegrationEvent
        {
            OrderId = Guid.NewGuid(),
            OrderNumber = "POST-RESTART",
        };
        await BrokerTestSetup.PublishRawAsync(
            fresh, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
            serializer.Serialize(afterRestart), afterRestart.EventId.ToString(), "corr-restart");

        BasicGetResult? first = await BrokerTestSetup.ConsumeOneAsync(fresh, queue, TimeSpan.FromSeconds(10));
        Assert.NotNull(first);
        Assert.Equal(beforeRestart.EventId.ToString(), first.BasicProperties.MessageId);

        BasicGetResult? second = await BrokerTestSetup.ConsumeOneAsync(fresh, queue, TimeSpan.FromSeconds(10));
        Assert.NotNull(second);
        Assert.Equal(afterRestart.EventId.ToString(), second.BasicProperties.MessageId);
    }

    [Fact]
    public async Task Consumers_receive_events_for_every_bound_routing_key()
    {
        await using ServiceProvider provider = BrokerTestSetup
            .BuildServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString())
            .BuildServiceProvider();
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        string queue = $"test.{Guid.NewGuid():N}.multikey";
        var consumer = new MultiKeyConsumer(
            provider.GetRequiredService<RabbitMqConnectionManager>(),
            options,
            provider,
            provider.GetRequiredService<ILoggerFactory>(),
            queue);
        await consumer.StartAsync(default);
        try
        {
            var created = new StoreCreatedIntegrationEvent
            {
                StoreId = Guid.NewGuid(),
                MerchantId = Guid.NewGuid(),
                Name = "Branch One",
            };
            await BrokerTestSetup.PublishRawAsync(
                connection, options.Exchange, MessagingTopology.RoutingKeys.StoreCreated,
                serializer.Serialize(created), created.EventId.ToString(), "corr-multi");

            var updated = new StoreUpdatedIntegrationEvent
            {
                StoreId = created.StoreId,
                MerchantId = created.MerchantId,
                Name = "Branch One Renamed",
            };
            await BrokerTestSetup.PublishRawAsync(
                connection, options.Exchange, MessagingTopology.RoutingKeys.StoreUpdated,
                serializer.Serialize(updated), updated.EventId.ToString(), "corr-multi");

            await BrokerTestSetup.WaitForAsync(
                () => Task.FromResult(consumer.Handled.Count == 2),
                TimeSpan.FromSeconds(10));

            Assert.IsType<StoreCreatedIntegrationEvent>(consumer.Handled.First(@event => @event.EventType == "merchant.store-created"));
            Assert.IsType<StoreUpdatedIntegrationEvent>(consumer.Handled.First(@event => @event.EventType == "merchant.store-updated"));
        }
        finally
        {
            await consumer.DisposeAsync();
        }
    }

    [Fact]
    public async Task Messages_wait_for_currently_offline_consumers()
    {
        await using ServiceProvider provider = BrokerTestSetup
            .BuildServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString())
            .BuildServiceProvider();
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        string queue = $"test.{Guid.NewGuid():N}.offline";
        await using (IChannel setup = await connection.CreateChannelAsync())
        {
            await setup.QueueDeclareAsync(
                queue, durable: true, exclusive: false, autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-dead-letter-exchange"] = MessagingTopology.DeadLetterExchange,
                });
            await setup.QueueBindAsync(queue, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced);
        }

        // Published while no consumer exists at all.
        var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid() };
        await BrokerTestSetup.PublishRawAsync(
            connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
            serializer.Serialize(integrationEvent), integrationEvent.EventId.ToString(), "corr-offline");
        await Task.Delay(500);

        var consumer = new RecordingConsumer(
            provider.GetRequiredService<RabbitMqConnectionManager>(),
            options,
            provider,
            provider.GetRequiredService<ILoggerFactory>(),
            queue);
        await consumer.StartAsync(default);
        try
        {
            await BrokerTestSetup.WaitForAsync(
                () => Task.FromResult(consumer.Handled.Count == 1),
                TimeSpan.FromSeconds(10));

            Assert.Equal(integrationEvent.EventId, Assert.Single(consumer.Handled).Event.EventId);
        }
        finally
        {
            await consumer.DisposeAsync();
        }
    }

    [Fact]
    public async Task Unacked_messages_are_redelivered_without_duplicate_business_records()
    {
        await using ServiceProvider provider = BrokerTestSetup
            .BuildConsumerServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString())
            .BuildServiceProvider();
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        string queue = $"test.{Guid.NewGuid():N}.redelivery";
        await using (IChannel setup = await connection.CreateChannelAsync())
        {
            await setup.QueueDeclareAsync(
                queue, durable: true, exclusive: false, autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-dead-letter-exchange"] = MessagingTopology.DeadLetterExchange,
                });
            await setup.QueueBindAsync(queue, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced);
        }

        var integrationEvent = new OrderPlacedIntegrationEvent
        {
            OrderId = Guid.NewGuid(),
            OrderNumber = "LOC-REDELIVER",
        };
        await BrokerTestSetup.PublishRawAsync(
            connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
            serializer.Serialize(integrationEvent), integrationEvent.EventId.ToString(), "corr-redelivery");

        // A consumer fetches the message and dies before acknowledging: the broker requeues it.
        await using (IChannel doomed = await connection.CreateChannelAsync())
        {
            BasicGetResult? unacked = await doomed.BasicGetAsync(queue, autoAck: false);
            Assert.NotNull(unacked);
        }

        var consumer = new BusinessConsumer(
            provider.GetRequiredService<RabbitMqConnectionManager>(),
            options,
            provider,
            provider.GetRequiredService<ILoggerFactory>(),
            queue);
        await consumer.StartAsync(default);
        try
        {
            await BrokerTestSetup.WaitForAsync(
                async () => await BusinessRowCountAsync(provider) == 1,
                TimeSpan.FromSeconds(10));

            Assert.Single(consumer.HandledOrders);
        }
        finally
        {
            await consumer.DisposeAsync();
        }

        // The redelivered event ran the handler once and left exactly one business record.
        Assert.Equal(1, await BusinessRowCountAsync(provider));
        InboxMessage? inbox = await InboxRowAsync(provider, integrationEvent.EventId);
        Assert.NotNull(inbox);
        Assert.Equal(InboxStatus.Processed, inbox.Status);
    }

    [Fact]
    public async Task Poison_and_malformed_messages_are_dead_lettered_without_blocking_the_queue()
    {
        await using ServiceProvider provider = BrokerTestSetup
            .BuildServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString())
            .BuildServiceProvider();
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        string queue = $"test.{Guid.NewGuid():N}.poison";
        string deadQueue = $"test.{Guid.NewGuid():N}.poison.dead";
        var consumer = new RecordingConsumer(
            provider.GetRequiredService<RabbitMqConnectionManager>(),
            options,
            provider,
            provider.GetRequiredService<ILoggerFactory>(),
            queue);
        await consumer.StartAsync(default);
        try
        {
            await using (IChannel setup = await connection.CreateChannelAsync())
            {
                await setup.QueueDeclareAsync(deadQueue, durable: true, exclusive: false, autoDelete: false);
                await setup.QueueBindAsync(deadQueue, MessagingTopology.DeadLetterExchange, "order.placed");
            }

            // Poison 1: an unregistered event type cannot be deserialized.
            var unknownType = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid() };
            await BrokerTestSetup.PublishRawAsync(
                connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
                serializer.Serialize(unknownType), unknownType.EventId.ToString(), "corr-poison",
                eventType: "nope.nothing");

            // Poison 2: a malformed payload with a registered type.
            var malformed = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid() };
            await BrokerTestSetup.PublishRawAsync(
                connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
                "{not valid json", malformed.EventId.ToString(), "corr-poison");

            // The poisons are dead-lettered instead of stalling the queue.
            BasicGetResult? firstDead = await BrokerTestSetup.ConsumeOneAsync(connection, deadQueue, TimeSpan.FromSeconds(10));
            BasicGetResult? secondDead = await BrokerTestSetup.ConsumeOneAsync(connection, deadQueue, TimeSpan.FromSeconds(10));
            Assert.NotNull(firstDead);
            Assert.NotNull(secondDead);
            Assert.Equal(unknownType.EventId.ToString(), firstDead.BasicProperties.MessageId);
            Assert.Equal(malformed.EventId.ToString(), secondDead.BasicProperties.MessageId);

            // Normal traffic still flows afterwards.
            var healthy = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid(), OrderNumber = "LOC-HEALTHY" };
            await BrokerTestSetup.PublishRawAsync(
                connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
                serializer.Serialize(healthy), healthy.EventId.ToString(), "corr-poison");

            await BrokerTestSetup.WaitForAsync(
                () => Task.FromResult(consumer.Handled.Count == 1),
                TimeSpan.FromSeconds(10));

            OrderPlacedIntegrationEvent typed = Assert.IsType<OrderPlacedIntegrationEvent>(
                Assert.Single(consumer.Handled).Event);
            Assert.Equal("LOC-HEALTHY", typed.OrderNumber);
        }
        finally
        {
            await consumer.DisposeAsync();
        }
    }

    [Fact]
    public async Task Future_event_versions_are_processed_normally()
    {
        await using ServiceProvider provider = BrokerTestSetup
            .BuildServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString())
            .BuildServiceProvider();
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        string queue = $"test.{Guid.NewGuid():N}.version";
        var consumer = new RecordingConsumer(
            provider.GetRequiredService<RabbitMqConnectionManager>(),
            options,
            provider,
            provider.GetRequiredService<ILoggerFactory>(),
            queue);
        await consumer.StartAsync(default);
        try
        {
            // A producer ahead of the consumer's schema: the envelope version travels through
            // and the event is still handled rather than dropped.
            var future = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid(), EventVersion = 99 };
            await BrokerTestSetup.PublishRawAsync(
                connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
                serializer.Serialize(future), future.EventId.ToString(), "corr-version");

            await BrokerTestSetup.WaitForAsync(
                () => Task.FromResult(consumer.Handled.Count == 1),
                TimeSpan.FromSeconds(10));

            OrderPlacedIntegrationEvent typed = Assert.IsType<OrderPlacedIntegrationEvent>(
                Assert.Single(consumer.Handled).Event);
            Assert.Equal(99, typed.EventVersion);
        }
        finally
        {
            await consumer.DisposeAsync();
        }
    }

    [Fact]
    public async Task Consumers_resume_processing_after_a_broker_restart()
    {
        RabbitMqOptions options;
        string queue = $"test.{Guid.NewGuid():N}.resume";
        var sink = new System.Collections.Concurrent.ConcurrentQueue<ObservedDelivery>();

        // Hosted exactly like production, so the self-healing subscription watchdog is what
        // brings the consumer back after the outage.
        ServiceCollection services = BrokerTestSetup
            .BuildServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString());
        services.AddScoped(serviceProvider => new RecordingConsumer(
            serviceProvider.GetRequiredService<RabbitMqConnectionManager>(),
            serviceProvider.GetRequiredService<RabbitMqOptions>(),
            serviceProvider,
            serviceProvider.GetRequiredService<ILoggerFactory>(),
            queue,
            sink));
        await using ServiceProvider consumerProvider = services.BuildServiceProvider();
        options = consumerProvider.GetRequiredService<RabbitMqOptions>();
        using RecordingConsumerWorker worker = new(
            consumerProvider, consumerProvider.GetRequiredService<ILoggerFactory>());
        await worker.StartAsync(default);
        try
        {
            // BackgroundService.StartAsync returns before the consumer has subscribed, so
            // wait for the queue to exist with its consumer before starting the outage.
            IConnection preRestart =
                await consumerProvider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
            await BrokerTestSetup.WaitForAsync(async () =>
            {
                try
                {
                    await using IChannel probe = await preRestart.CreateChannelAsync();
                    QueueDeclareOk passive = await probe.QueueDeclarePassiveAsync(queue);
                    return passive.ConsumerCount == 1;
                }
                catch (OperationInterruptedException)
                {
                    return false;
                }
            }, TimeSpan.FromSeconds(10));

            await _fixture.RestartAsync();

            // Publish through a fresh connection once the broker accepts clients again; the
            // hosted consumer must reconnect and pick the queue back up.
            var freshFactory = new ConnectionFactory { Uri = new Uri(_fixture.ConnectionString) };
            await using IConnection fresh = await freshFactory.CreateConnectionAsync();
            var serializer = new JsonEventSerializer();
            var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid(), OrderNumber = "LOC-RESUME" };

            await PublishWithRetryAsync(
                fresh, options.Exchange, serializer.Serialize(integrationEvent),
                integrationEvent.EventId.ToString(), TimeSpan.FromSeconds(30));

            DateTimeOffset deadline = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(45);
            while (sink.IsEmpty && DateTimeOffset.UtcNow < deadline)
            {
                await Task.Delay(250);
            }

            if (sink.IsEmpty)
            {
                await using IChannel probe = await fresh.CreateChannelAsync();
                QueueDeclareOk passive = await probe.QueueDeclarePassiveAsync(queue);
                throw new TimeoutException(
                    $"Consumer did not resume; queue depth = {passive.MessageCount}, consumer count = {passive.ConsumerCount}. "
                    + $"Consumer endpoint was {_fixture.InitialConnectionString}, broker endpoint is {_fixture.ConnectionString}.");
            }

            OrderPlacedIntegrationEvent typed = Assert.IsType<OrderPlacedIntegrationEvent>(
                sink.Single().Event);
            Assert.Equal("LOC-RESUME", typed.OrderNumber);
        }
        finally
        {
            await worker.StopAsync(default);
        }
    }

    private static async Task PublishWithRetryAsync(
        IConnection connection,
        string exchange,
        string payload,
        string messageId,
        TimeSpan timeout)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;
        Exception? lastError = null;

        while (DateTimeOffset.UtcNow < deadline)
        {
            try
            {
                await BrokerTestSetup.PublishRawAsync(
                    connection, exchange, MessagingTopology.RoutingKeys.OrderPlaced, payload, messageId, messageId);
                return;
            }
            catch (Exception exception)
            {
                lastError = exception;
                await Task.Delay(500);
            }
        }

        throw new InvalidOperationException("Could not publish after the broker restarted.", lastError);
    }

    private static async Task<int> BusinessRowCountAsync(ServiceProvider provider)
    {
        IServiceScope scope = provider.CreateScope();
        try
        {
            ConsumerDb db = scope.ServiceProvider.GetRequiredService<ConsumerDb>();
            return await db.HandledOrders.CountAsync();
        }
        finally
        {
            if (scope is IAsyncDisposable asyncDisposable)
            {
                await asyncDisposable.DisposeAsync();
            }
            else
            {
                scope.Dispose();
            }
        }
    }

    private static async Task<InboxMessage?> InboxRowAsync(ServiceProvider provider, Guid eventId)
    {
        IServiceScope scope = provider.CreateScope();
        try
        {
            ConsumerDb db = scope.ServiceProvider.GetRequiredService<ConsumerDb>();
            return await db.Set<InboxMessage>().FirstOrDefaultAsync(row => row.EventId == eventId);
        }
        finally
        {
            if (scope is IAsyncDisposable asyncDisposable)
            {
                await asyncDisposable.DisposeAsync();
            }
            else
            {
                scope.Dispose();
            }
        }
    }
}
