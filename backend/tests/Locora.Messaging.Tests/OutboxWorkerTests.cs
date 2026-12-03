using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Order;
using Locora.BuildingBlocks.Messaging.Abstractions;
using Locora.BuildingBlocks.Messaging.Outbox;
using Locora.BuildingBlocks.Messaging.Persistence;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Locora.BuildingBlocks.Messaging.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using RabbitMQ.Client;
using Xunit;

namespace Locora.Messaging.Tests;

[Collection(BrokerCollection.Name)]
public sealed class OutboxWorkerTests(BrokerFixture fixture)
{
    private readonly BrokerFixture _fixture = fixture;

    [Fact]
    public async Task Worker_publishes_pending_messages_and_marks_them_processed()
    {
        string databaseName = Guid.NewGuid().ToString();
        IConfiguration configuration = BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString);
        await using ServiceProvider provider =
            BrokerTestSetup.BuildServices(configuration, databaseName).BuildServiceProvider();
        IConnection connection =
            await provider.GetRequiredService<RabbitMqConnectionManager>().GetConnectionAsync(default);

        var integrationEvent = new OrderPlacedIntegrationEvent
        {
            OrderId = Guid.NewGuid(),
            TotalAmount = 27.99m,
            CorrelationId = "corr-outbox",
        };
        string queue = $"test.{Guid.NewGuid():N}.outbox";
        await using (IChannel setup = await connection.CreateChannelAsync())
        {
            await setup.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false);
            await setup.QueueBindAsync(queue, MessagingTopology.Exchange, MessagingTopology.RoutingKeys.OrderPlaced);
        }

        await SeedPendingAsync(databaseName, integrationEvent);

        using OutboxPublisherWorker worker = new(
            provider,
            provider.GetRequiredService<RabbitMqOptions>(),
            configuration,
            NullLogger<OutboxPublisherWorker>.Instance);
        await worker.StartAsync(default);
        try
        {
            await BrokerTestSetup.WaitForAsync(
                async () => (await ReadRowAsync(databaseName, integrationEvent.EventId))?.Status == OutboxStatus.Published,
                TimeSpan.FromSeconds(10));
        }
        finally
        {
            await worker.StopAsync(default);
        }

        OutboxMessage row = (await ReadRowAsync(databaseName, integrationEvent.EventId))!;
        Assert.Equal(OutboxStatus.Published, row.Status);
        Assert.NotNull(row.ProcessedAt);
        Assert.Equal(0, row.RetryCount);
        Assert.Null(row.Error);

        BasicGetResult? delivered = await BrokerTestSetup.ConsumeOneAsync(connection, queue, TimeSpan.FromSeconds(10));
        Assert.NotNull(delivered);
        Assert.Equal(integrationEvent.EventId.ToString(), delivered.BasicProperties.MessageId);
    }

    [Fact]
    public async Task Worker_retries_failed_publishes_until_the_configured_limit()
    {
        string databaseName = Guid.NewGuid().ToString();
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:RabbitMq"] = _fixture.ConnectionString,
            ["RabbitMq:RetryLimit"] = "2",
            ["Messaging:Outbox:IntervalSeconds"] = "0",
        }).Build();

        ServiceCollection services = BrokerTestSetup.BuildServices(configuration, databaseName);
        services.AddSingleton<IEventBus>(new ThrowingEventBus());
        await using ServiceProvider provider = services.BuildServiceProvider();

        var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid() };
        await SeedPendingAsync(databaseName, integrationEvent);

        using OutboxPublisherWorker worker = new(
            provider,
            provider.GetRequiredService<RabbitMqOptions>(),
            configuration,
            NullLogger<OutboxPublisherWorker>.Instance);
        await worker.StartAsync(default);
        try
        {
            await BrokerTestSetup.WaitForAsync(
                async () => (await ReadRowAsync(databaseName, integrationEvent.EventId))?.Status == OutboxStatus.Failed,
                TimeSpan.FromSeconds(10));
        }
        finally
        {
            await worker.StopAsync(default);
        }

        // Exhausted rows keep their error and stay queryable: no silent data loss.
        OutboxMessage row = (await ReadRowAsync(databaseName, integrationEvent.EventId))!;
        Assert.Equal(OutboxStatus.Failed, row.Status);
        Assert.Equal(2, row.RetryCount);
        Assert.Contains("broker down", row.Error);
        Assert.Null(row.ProcessedAt);
    }

    [Fact]
    public async Task Concurrent_workers_settle_the_same_message_without_losing_it()
    {
        string databaseName = Guid.NewGuid().ToString();
        IConfiguration configuration = BrokerTestSetup.BuildConfiguration(_fixture.ConnectionString);
        await using ServiceProvider provider =
            BrokerTestSetup.BuildServices(configuration, databaseName).BuildServiceProvider();

        var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid() };
        await SeedPendingAsync(databaseName, integrationEvent);

        // Two workers racing the same pending row: both may publish (at-least-once), and the
        // inbox deduplicates downstream, but the row must end up published exactly once.
        using OutboxPublisherWorker first = new(
            provider, provider.GetRequiredService<RabbitMqOptions>(), configuration,
            NullLogger<OutboxPublisherWorker>.Instance);
        using OutboxPublisherWorker second = new(
            provider, provider.GetRequiredService<RabbitMqOptions>(), configuration,
            NullLogger<OutboxPublisherWorker>.Instance);
        await first.StartAsync(default);
        await second.StartAsync(default);
        try
        {
            await BrokerTestSetup.WaitForAsync(
                async () => (await ReadRowAsync(databaseName, integrationEvent.EventId))?.Status == OutboxStatus.Published,
                TimeSpan.FromSeconds(10));
        }
        finally
        {
            await first.StopAsync(default);
            await second.StopAsync(default);
        }

        await using MessagingDb db = NewDb(databaseName);
        List<OutboxMessage> rows = await db.Set<OutboxMessage>().ToListAsync();
        OutboxMessage settled = Assert.Single(rows);
        Assert.Equal(OutboxStatus.Published, settled.Status);
        Assert.NotNull(settled.ProcessedAt);
    }

    private static MessagingDb NewDb(string databaseName) =>
        new(new DbContextOptionsBuilder<MessagingDb>().UseInMemoryDatabase(databaseName).Options);

    private static async Task SeedPendingAsync(string databaseName, OrderPlacedIntegrationEvent integrationEvent)
    {
        await using MessagingDb db = NewDb(databaseName);
        db.Add(new OutboxMessage
        {
            EventId = integrationEvent.EventId,
            EventType = integrationEvent.EventType,
            Payload = new JsonEventSerializer().Serialize(integrationEvent),
            CorrelationId = "corr-seed",
            OccurredAt = integrationEvent.OccurredAt,
            Status = OutboxStatus.Pending,
        });
        await db.SaveChangesAsync();
    }

    private static async Task<OutboxMessage?> ReadRowAsync(string databaseName, Guid eventId)
    {
        await using MessagingDb db = NewDb(databaseName);
        return await db.Set<OutboxMessage>().FirstOrDefaultAsync(row => row.EventId == eventId);
    }
}
