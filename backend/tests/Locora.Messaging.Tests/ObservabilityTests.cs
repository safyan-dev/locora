using System.Diagnostics;
using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Order;
using Locora.BuildingBlocks.Messaging.Abstractions;
using Locora.BuildingBlocks.Messaging.Inbox;
using Locora.BuildingBlocks.Messaging.Outbox;
using Locora.BuildingBlocks.Messaging.Persistence;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Locora.BuildingBlocks.Messaging.Serialization;
using Locora.BuildingBlocks.Messaging.Tracing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RabbitMQ.Client;
using Xunit;

namespace Locora.Messaging.Tests;

[Collection(BrokerCollection.Name)]
public sealed class ObservabilityTests(BrokerFixture fixture)
{
    private readonly BrokerFixture _fixture = fixture;

    [Fact]
    public async Task Publishing_logs_carry_event_metadata_correlation_and_duration()
    {
        string databaseName = Guid.NewGuid().ToString();
        IConfiguration configuration = BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString);
        using CapturingLoggerProvider capturing = new();
        ServiceCollection services = BrokerTestSetup.BuildServices(configuration, databaseName);
        services.AddLogging(logging => logging.ClearProviders().AddProvider(capturing));
        await using ServiceProvider provider = services.BuildServiceProvider();
        await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);

        var integrationEvent = new OrderPlacedIntegrationEvent
        {
            OrderId = Guid.NewGuid(),
            TotalAmount = 27.99m,
            CorrelationId = "corr-publish-log",
        };
        await BrokerTestSetup.SeedPendingAsync(databaseName, integrationEvent);

        using OutboxPublisherWorker worker = new(
            provider,
            provider.GetRequiredService<RabbitMqOptions>(),
            configuration,
            provider.GetRequiredService<ILogger<OutboxPublisherWorker>>());
        await worker.StartAsync(default);
        try
        {
            await BrokerTestSetup.WaitForAsync(
                async () => (await OutboxStatusAsync(provider, integrationEvent.EventId)) == OutboxStatus.Published,
                TimeSpan.FromSeconds(10));
        }
        finally
        {
            await worker.StopAsync(default);
        }

        CapturedLog? published = capturing.Entries.FirstOrDefault(
            entry => entry.Message.Contains("Published", StringComparison.Ordinal));
        Assert.NotNull(published);
        Assert.Equal("order.placed", published.State["EventType"]!.ToString());
        Assert.Equal(integrationEvent.EventId.ToString(), published.State["EventId"]!.ToString());
        Assert.Equal("corr-publish-log", published.State["CorrelationId"]!.ToString());
        Assert.True(Convert.ToInt64(published.State["ElapsedMs"], System.Globalization.CultureInfo.InvariantCulture) >= 0);
    }

    [Fact]
    public async Task Consumption_logs_carry_event_metadata_and_duration()
    {
        using CapturingLoggerProvider capturing = new();
        await using ServiceProvider provider = BuildProviderWithLogger(capturing);
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        string queue = $"test.{Guid.NewGuid():N}.obs.consume";
        var consumer = new RecordingConsumer(
            provider.GetRequiredService<RabbitMqConnectionManager>(),
            options,
            provider,
            provider.GetRequiredService<ILoggerFactory>(),
            queue);
        await consumer.StartAsync(default);
        try
        {
            var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid(), CorrelationId = "corr-consume-log" };
            await BrokerTestSetup.PublishRawAsync(
                connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
                serializer.Serialize(integrationEvent), integrationEvent.EventId.ToString(), "corr-consume-log");

            await BrokerTestSetup.WaitForAsync(
                () => Task.FromResult(consumer.Handled.Count == 1),
                TimeSpan.FromSeconds(10));

            CapturedLog? consumed = capturing.Entries.FirstOrDefault(
                entry => entry.Message.Contains("Consumed", StringComparison.Ordinal));
            Assert.NotNull(consumed);
            Assert.Equal("order.placed", consumed.State["EventType"]!.ToString());
            Assert.Equal(integrationEvent.EventId.ToString(), consumed.State["EventId"]!.ToString());
            Assert.True(Convert.ToInt64(consumed.State["ElapsedMs"], System.Globalization.CultureInfo.InvariantCulture) >= 0);
        }
        finally
        {
            await consumer.DisposeAsync();
        }
    }

    [Fact]
    public async Task Failed_consumption_logs_the_event_and_the_error()
    {
        using CapturingLoggerProvider capturing = new();
        await using ServiceProvider provider = BuildProviderWithLogger(capturing);
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        string queue = $"test.{Guid.NewGuid():N}.obs.failure";
        string deadQueue = $"test.{Guid.NewGuid():N}.obs.failure.dead";
        var consumer = new FailingConsumer(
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

            var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid() };
            await BrokerTestSetup.PublishRawAsync(
                connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
                serializer.Serialize(integrationEvent), integrationEvent.EventId.ToString(), "corr-failure-log");

            BasicGetResult? dead = await BrokerTestSetup.ConsumeOneAsync(connection, deadQueue, TimeSpan.FromSeconds(10));
            Assert.NotNull(dead);

            CapturedLog? failure = capturing.Entries.FirstOrDefault(
                entry => entry.Level == LogLevel.Error && entry.Message.Contains("Failed to consume", StringComparison.Ordinal));
            Assert.NotNull(failure);
            Assert.Equal("order.placed", failure.State["EventType"]!.ToString());
            Assert.Equal(integrationEvent.EventId.ToString(), failure.State["MessageId"]!.ToString());
            Assert.Equal(queue, failure.State["Queue"]!.ToString());
            Assert.NotNull(failure.Exception);
        }
        finally
        {
            await consumer.DisposeAsync();
        }
    }

    [Fact]
    public async Task Logs_do_not_leak_payload_contents_or_credentials()
    {
        using CapturingLoggerProvider capturing = new();
        ServiceCollection services = BrokerTestSetup
            .BuildConsumerServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString());
        services.AddLogging(logging => logging.ClearProviders().AddProvider(capturing));
        await using ServiceProvider provider = services.BuildServiceProvider();
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        string queue = $"test.{Guid.NewGuid():N}.obs.leak";
        var consumer = new BusinessConsumer(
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
                OrderNumber = "CARD-4111-1111-1111-1111",
                DeliveryAddress = "42 Private Lane, private.customer@example.test",
            };
            await BrokerTestSetup.PublishRawAsync(
                connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
                serializer.Serialize(integrationEvent), integrationEvent.EventId.ToString(), "corr-leak");

            await BrokerTestSetup.WaitForAsync(
                () => Task.FromResult(consumer.HandledOrders.Count == 1),
                TimeSpan.FromSeconds(10));

            foreach (CapturedLog entry in capturing.Entries)
            {
                Assert.DoesNotContain("4111-1111", entry.Message);
                Assert.DoesNotContain("42 Private Lane", entry.Message);
                Assert.DoesNotContain("private.customer", entry.Message);
                Assert.DoesNotContain("amqp://", entry.Message);
                Assert.DoesNotContain("s3cr3t-pw", entry.Message);
            }
        }
        finally
        {
            await consumer.DisposeAsync();
        }
    }

    [Fact]
    public async Task Traces_connect_publishing_and_consumption()
    {
        List<Activity> captured = [];
        ActivityListener listener = new()
        {
            ShouldListenTo = source => source.Name == MessagingTracing.SourceName,
            Sample = SampleEverything,
            ActivityStopped = captured.Add,
        };
        ActivitySource.AddActivityListener(listener);
        try
        {
            await using ServiceProvider provider = BrokerTestSetup
                .BuildServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString())
                .BuildServiceProvider();
            RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();

            string queue = $"test.{Guid.NewGuid():N}.obs.trace";
            var consumer = new RecordingConsumer(
                provider.GetRequiredService<RabbitMqConnectionManager>(),
                options,
                provider,
                provider.GetRequiredService<ILoggerFactory>(),
                queue);
            await consumer.StartAsync(default);
            try
            {
                var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid(), CorrelationId = "corr-trace" };
                await provider.GetRequiredService<IEventBus>().PublishAsync(integrationEvent);

                await BrokerTestSetup.WaitForAsync(
                    () => Task.FromResult(consumer.Handled.Count == 1),
                    TimeSpan.FromSeconds(10));

                Activity? published = captured.FirstOrDefault(activity => activity.DisplayName == "messaging publish");
                Activity? consumed = captured.FirstOrDefault(activity => activity.DisplayName == "messaging consume");
                Assert.NotNull(published);
                Assert.NotNull(consumed);

                // The consumer's span joins the publisher's trace and is its direct child.
                Assert.Equal(published.TraceId, consumed.TraceId);
                Assert.Equal(published.SpanId, consumed.ParentSpanId);
                Assert.Equal("order.placed", published.Tags.First(tag => tag.Key == "locora.event.type").Value);
                Assert.Equal("order.placed", consumed.Tags.First(tag => tag.Key == "locora.event.type").Value);
            }
            finally
            {
                await consumer.DisposeAsync();
            }
        }
        finally
        {
            listener.Dispose();
        }
    }

    [Fact]
    public async Task Correlation_and_causation_flow_through_the_whole_chain()
    {
        using CapturingLoggerProvider capturing = new();
        var sink = new System.Collections.Concurrent.ConcurrentQueue<ObservedDelivery>();
        ServiceCollection services = BrokerTestSetup
            .BuildConsumerServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString());
        services.AddLogging(logging => logging.ClearProviders().AddProvider(capturing));
        services.AddScoped(serviceProvider => new ChainingConsumer(
            serviceProvider.GetRequiredService<RabbitMqConnectionManager>(),
            serviceProvider.GetRequiredService<RabbitMqOptions>(),
            serviceProvider,
            serviceProvider.GetRequiredService<ILoggerFactory>(),
            $"test.{Guid.NewGuid():N}.chain",
            sink));
        await using ServiceProvider provider = services.BuildServiceProvider();
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);
        RabbitMqOptions options = provider.GetRequiredService<RabbitMqOptions>();
        var serializer = new JsonEventSerializer();

        AsyncServiceScope scope = provider.CreateAsyncScope();
        try
        {
            string queue = $"test.{Guid.NewGuid():N}.chain";
            ChainingConsumer consumer = scope.ServiceProvider.GetRequiredService<ChainingConsumer>();
            await consumer.StartAsync(default);
            try
            {
                var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid(), CorrelationId = "corr-chain" };
                await BrokerTestSetup.PublishRawAsync(
                    connection, options.Exchange, MessagingTopology.RoutingKeys.OrderPlaced,
                    serializer.Serialize(integrationEvent), integrationEvent.EventId.ToString(), "corr-chain");

                await BrokerTestSetup.WaitForAsync(
                    () => Task.FromResult(sink.Count == 1),
                    TimeSpan.FromSeconds(10));

                ConsumerDb db = scope.ServiceProvider.GetRequiredService<ConsumerDb>();
                OutboxMessage produced = Assert.Single(await db.Set<OutboxMessage>().ToListAsync());
                Assert.Equal("order.cancelled", produced.EventType);

                // The produced event inherits the correlation of the operation and is caused
                // by the exact event that was consumed.
                Assert.Equal("corr-chain", produced.CorrelationId);
                Assert.Equal(integrationEvent.EventId, produced.CausationId);
            }
            finally
            {
                await consumer.DisposeAsync();
            }
        }
        finally
        {
            await scope.DisposeAsync();
        }
    }

    private static ActivitySamplingResult SampleEverything(ref ActivityCreationOptions<ActivityContext> _) =>
        ActivitySamplingResult.AllData;

    private ServiceProvider BuildProviderWithLogger(CapturingLoggerProvider capturing)
    {
        ServiceCollection services = BrokerTestSetup
            .BuildConsumerServices(BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString), Guid.NewGuid().ToString());
        services.AddLogging(logging => logging.ClearProviders().AddProvider(capturing));

        return services.BuildServiceProvider();
    }

    private static async Task<OutboxStatus?> OutboxStatusAsync(ServiceProvider provider, Guid eventId)
    {
        await using AsyncServiceScope scope = provider.CreateAsyncScope();
        DbContext db = scope.ServiceProvider.GetRequiredService<DbContext>();
        OutboxMessage? row = await db.Set<OutboxMessage>().FirstOrDefaultAsync(message => message.EventId == eventId);
        return row?.Status;
    }
}

/// <summary>Records every structured log entry so tests can assert metadata and content.</summary>
internal sealed class CapturingLoggerProvider : ILoggerProvider
{
    public List<CapturedLog> Entries { get; } = [];

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, Entries);

    public void Dispose()
    {
    }
}

internal sealed record CapturedLog(
    LogLevel Level,
    string Category,
    IReadOnlyDictionary<string, object?> State,
    string Message,
    Exception? Exception);

internal sealed class CapturingLogger(string category, List<CapturedLog> sink) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);

        Dictionary<string, object?> values = [];

        if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
        {
            foreach (KeyValuePair<string, object?> pair in pairs)
            {
                values[pair.Key] = pair.Value;
            }
        }

        sink.Add(new CapturedLog(logLevel, category, values, formatter(state, exception), exception));
    }
}
