using System.Collections.Concurrent;
using System.Text;
using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Merchant;
using Locora.BuildingBlocks.Contracts.Order;
using Locora.BuildingBlocks.Messaging;
using Locora.BuildingBlocks.Messaging.Abstractions;
using Locora.BuildingBlocks.Messaging.Inbox;
using Locora.BuildingBlocks.Messaging.Outbox;
using Locora.BuildingBlocks.Messaging.Persistence;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Locora.BuildingBlocks.Messaging.Serialization;
using Locora.SharedKernel;
using Locora.SharedKernel.Abstractions.Correlation;
using Locora.SharedKernel.Abstractions.DomainEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace Locora.Messaging.Tests;

internal sealed record ObservedDelivery(IIntegrationEvent Event, string CorrelationId, string? CausationId);

/// <summary>Consumer used by the broker tests; records every handled delivery.</summary>
internal sealed class RecordingConsumer(
    RabbitMqConnectionManager connectionManager,
    RabbitMqOptions options,
    IServiceProvider services,
    ILoggerFactory loggerFactory,
    string queueName,
    ConcurrentQueue<ObservedDelivery>? sharedSink = null) : RabbitMqConsumerBase(connectionManager, options, services, loggerFactory)
{
    private readonly ConcurrentQueue<ObservedDelivery> _handled = sharedSink ?? [];

    public IReadOnlyCollection<ObservedDelivery> Handled => _handled;

    protected override string QueueName => queueName;

    protected override Type EventType => typeof(OrderPlacedIntegrationEvent);

    protected override Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        ICorrelationContext correlation = Services.GetRequiredService<ICorrelationContext>();
        _handled.Enqueue(new ObservedDelivery(integrationEvent, correlation.CorrelationId, correlation.CausationId));

        return Task.CompletedTask;
    }
}

/// <summary>Consumer used by the broker tests; always fails, so messages dead-letter.</summary>
internal sealed class FailingConsumer(
    RabbitMqConnectionManager connectionManager,
    RabbitMqOptions options,
    IServiceProvider services,
    ILoggerFactory loggerFactory,
    string queueName) : RabbitMqConsumerBase(connectionManager, options, services, loggerFactory)
{
    protected override string QueueName => queueName;

    protected override Type EventType => typeof(OrderPlacedIntegrationEvent);

    protected override Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("handler exploded");
}

/// <summary>Hosts a RecordingConsumer through the production self-healing hosted service.</summary>
internal sealed class RecordingConsumerWorker(IServiceProvider provider, ILoggerFactory loggerFactory)
    : ConsumerHostedService<RecordingConsumer>(provider, loggerFactory);

/// <summary>IEventBus stub that always fails, so outbox rows take the retry path.</summary>
internal sealed class ThrowingEventBus : IEventBus
{
    public Task PublishAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("broker down");
}

/// <summary>Consumer that produces a follow-up integration event, to observe the full trace of context.</summary>
internal sealed class ChainingConsumer(
    RabbitMqConnectionManager connectionManager,
    RabbitMqOptions options,
    IServiceProvider services,
    ILoggerFactory loggerFactory,
    string queueName,
    ConcurrentQueue<ObservedDelivery> sink) : RabbitMqConsumerBase(connectionManager, options, services, loggerFactory)
{
    protected override string QueueName => queueName;

    protected override Type EventType => typeof(OrderPlacedIntegrationEvent);

    protected override Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var placed = (OrderPlacedIntegrationEvent)integrationEvent;

        Services.GetRequiredService<IOutboxWriter>().Enqueue(new OrderCancelledIntegrationEvent
        {
            OrderId = placed.OrderId,
            OrderNumber = placed.OrderNumber,
        });

        sink.Enqueue(new ObservedDelivery(integrationEvent, Services.GetRequiredService<ICorrelationContext>().CorrelationId, null));

        return Task.CompletedTask;
    }
}

/// <summary>Consumer that persists a business record per handled event, as real consumers do.</summary>
internal sealed class BusinessConsumer(
    RabbitMqConnectionManager connectionManager,
    RabbitMqOptions options,
    IServiceProvider services,
    ILoggerFactory loggerFactory,
    string queueName) : RabbitMqConsumerBase(connectionManager, options, services, loggerFactory)
{
    private readonly ConcurrentQueue<Guid> _handledOrders = new();

    public IReadOnlyCollection<Guid> HandledOrders => _handledOrders;

    protected override string QueueName => queueName;

    protected override Type EventType => typeof(OrderPlacedIntegrationEvent);

    protected override Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var placed = (OrderPlacedIntegrationEvent)integrationEvent;
        DbContext db = Services.GetRequiredService<DbContext>();
        db.Add(new HandledOrder
        {
            Id = Guid.NewGuid(),
            EventId = integrationEvent.EventId,
            OrderId = placed.OrderId,
            OrderNumber = placed.OrderNumber,
        });

        _handledOrders.Enqueue(placed.OrderId);

        // The inbox guard commits this row together with the inbox record.
        return Task.CompletedTask;
    }
}

/// <summary>Consumer bound to several routing keys, as the store-address consumer is.</summary>
internal sealed class MultiKeyConsumer(
    RabbitMqConnectionManager connectionManager,
    RabbitMqOptions options,
    IServiceProvider services,
    ILoggerFactory loggerFactory,
    string queueName) : RabbitMqConsumerBase(connectionManager, options, services, loggerFactory)
{
    private readonly ConcurrentQueue<IIntegrationEvent> _handled = new();

    public IReadOnlyCollection<IIntegrationEvent> Handled => _handled;

    protected override string QueueName => queueName;

    protected override Type EventType => typeof(StoreCreatedIntegrationEvent);

    protected override string[] RoutingKeys =>
    [
        MessagingTopology.RoutingKeys.StoreCreated,
        MessagingTopology.RoutingKeys.StoreUpdated,
    ];

    protected override Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        _handled.Enqueue(integrationEvent);
        return Task.CompletedTask;
    }
}

internal sealed class HandledOrder
{
    public Guid Id { get; init; }

    public Guid EventId { get; init; }

    public Guid OrderId { get; init; }

    public string OrderNumber { get; init; } = string.Empty;
}

/// <summary>DbContext with the inbox plus a business table, as production consumers use.</summary>
internal sealed class ConsumerDb(DbContextOptions<ConsumerDb> options) : DbContext(options)
{
    public DbSet<HandledOrder> HandledOrders => Set<HandledOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Consumers that produce follow-up events need the outbox mapped as well.
        modelBuilder.ApplyOutbox();
        modelBuilder.ApplyInbox();
        modelBuilder.Entity<HandledOrder>(entity =>
        {
            entity.ToTable("handled_orders");
            entity.HasKey(order => order.Id);
        });

        base.OnModelCreating(modelBuilder);
    }
}

/// <summary>Writes hosted-service decisions to the test console for diagnosis.</summary>
internal sealed class ConsoleTestLoggerProvider : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new ConsoleTestLogger(categoryName);

    public void Dispose()
    {
    }

    private sealed class ConsoleTestLogger(string categoryName) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            string text = formatter(state, exception);

            if (exception is not null)
            {
                text = $"{text}\n  -> {exception}";

                for (Exception? inner = exception.InnerException; inner is not null; inner = inner.InnerException)
                {
                    text = $"{text}\n  => {inner.GetType().Name}: {inner.Message}";
                }
            }

            Console.WriteLine($"[{logLevel}] {categoryName}: {text}");
        }
    }
}

internal static class BrokerTestSetup
{
    public static IConfiguration BuildConfiguration(string connectionString) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:RabbitMq"] = connectionString,
        }).Build();

    public static ServiceCollection BuildServices(IConfiguration configuration, string databaseName)
    {
        ServiceCollection services = new();
        services.AddSharedKernel();
        services.AddLogging(loggingBuilder => loggingBuilder
            .AddProvider(new ConsoleTestLoggerProvider())
            .SetMinimumLevel(LogLevel.Information));
        services.AddMessagingPublishing(configuration);
        services.AddMessagingConsuming(configuration);
        services.AddDbContext<MessagingDb>(options =>
            options.UseInMemoryDatabase(databaseName));
        services.AddScoped<DbContext>(serviceProvider => serviceProvider.GetRequiredService<MessagingDb>());

        return services;
    }

    /// <summary>Services for a consumer that persists business records alongside its inbox.</summary>
    public static ServiceCollection BuildConsumerServices(IConfiguration configuration, string databaseName)
    {
        ServiceCollection services = new();
        services.AddSharedKernel();
        services.AddLogging(loggingBuilder => loggingBuilder
            .AddProvider(new ConsoleTestLoggerProvider())
            .SetMinimumLevel(LogLevel.Information));
        services.AddMessagingPublishing(configuration);
        services.AddMessagingConsuming(configuration);
        services.AddDbContext<ConsumerDb>(options =>
            options.UseInMemoryDatabase(databaseName));
        services.AddScoped<DbContext>(serviceProvider => serviceProvider.GetRequiredService<ConsumerDb>());

        return services;
    }

    public static async Task SeedPendingAsync(string databaseName, IIntegrationEvent integrationEvent)
    {
        await using MessagingDb db = new(
            new DbContextOptionsBuilder<MessagingDb>().UseInMemoryDatabase(databaseName).Options);

        db.Add(new OutboxMessage
        {
            EventId = integrationEvent.EventId,
            EventType = integrationEvent.EventType,
            Payload = new JsonEventSerializer().Serialize(integrationEvent),
            CorrelationId = integrationEvent.CorrelationId,
            OccurredAt = integrationEvent.OccurredAt,
            Status = OutboxStatus.Pending,
        });

        await db.SaveChangesAsync();
    }

    public static async Task PublishRawAsync(
        IConnection connection,
        string exchange,
        string routingKey,
        string payload,
        string messageId,
        string correlationId,
        string? eventType = null)
    {
        IChannel channel = await connection.CreateChannelAsync();
        var properties = new BasicProperties
        {
            Type = eventType ?? routingKey,
            MessageId = messageId,
            CorrelationId = correlationId,
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
        };

        await channel.BasicPublishAsync(
            exchange, routingKey, mandatory: true, basicProperties: properties,
            body: Encoding.UTF8.GetBytes(payload).AsMemory());
    }

    public static async Task<BasicGetResult?> ConsumeOneAsync(IConnection connection, string queue, TimeSpan timeout)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;

        while (DateTimeOffset.UtcNow < deadline)
        {
            await using IChannel channel = await connection.CreateChannelAsync();
            BasicGetResult? result = await channel.BasicGetAsync(queue, autoAck: true);

            if (result is not null)
            {
                return result;
            }

            await Task.Delay(100);
        }

        return null;
    }

    public static async Task WaitForAsync(Func<Task<bool>> condition, TimeSpan timeout)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;

        while (!await condition())
        {
            if (DateTimeOffset.UtcNow > deadline)
            {
                throw new TimeoutException("The expected broker state was not reached in time.");
            }

            await Task.Delay(100);
        }
    }
}
