using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Order;
using Locora.BuildingBlocks.Messaging.Abstractions;
using Locora.BuildingBlocks.Messaging.DomainEvents;
using Locora.BuildingBlocks.Messaging.Inbox;
using Locora.BuildingBlocks.Messaging.Outbox;
using Locora.BuildingBlocks.Messaging.Persistence;
using Locora.BuildingBlocks.Messaging.Serialization;
using Locora.Order.Domain.Events;
using Locora.SharedKernel.Abstractions.Correlation;
using Locora.SharedKernel.Abstractions.DomainEvents;
using Locora.SharedKernel.Abstractions.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using OrderEntity = Locora.Order.Domain.Entities.Order;

namespace Locora.Messaging.Tests;

internal sealed class Clock : IDateTimeProvider
{
    public DateTimeOffset UtcNow { get; } = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
}

internal sealed class CorrelationStub : ICorrelationContext
{
    private string _correlationId = string.Empty;
    private string? _causationId;

    public string CorrelationId => _correlationId;

    public string? CausationId => _causationId;

    public void Set(string correlationId, string? causationId = null)
    {
        _correlationId = correlationId;
        _causationId = causationId;
    }
}

/// <summary>Minimal DbContext with only the messaging tables.</summary>
internal sealed class MessagingDb(DbContextOptions<MessagingDb> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyOutbox();
        modelBuilder.ApplyInbox();
        base.OnModelCreating(modelBuilder);
    }
}

public sealed class EventSerializerTests
{
    [Fact]
    public void Round_trips_a_typed_order_event()
    {
        var serializer = new JsonEventSerializer();
        var original = new OrderPlacedIntegrationEvent
        {
            OrderId = Guid.NewGuid(),
            CustomerId = Guid.NewGuid(),
            StoreId = Guid.NewGuid(),
            OrderNumber = "LOC-1",
            DeliveryAddress = "9 Elm St",
            TotalAmount = 27.99m,
            CorrelationId = "corr-1",
        };

        IIntegrationEvent restored = serializer.Deserialize(serializer.Serialize(original), original.EventType);

        OrderPlacedIntegrationEvent typed = Assert.IsType<OrderPlacedIntegrationEvent>(restored);
        Assert.Equal(original.OrderId, typed.OrderId);
        Assert.Equal(original.TotalAmount, typed.TotalAmount);
        Assert.Equal(original.CorrelationId, typed.CorrelationId);
        Assert.Equal(original.EventId, typed.EventId);
    }

    [Fact]
    public void Unknown_event_type_is_rejected()
    {
        var serializer = new JsonEventSerializer();

        Assert.Throws<InvalidOperationException>(() => serializer.Deserialize("{}", "nope.nothing"));
    }
}

public sealed class OutboxTests
{
    private static MessagingDb NewDb() =>
        new(new DbContextOptionsBuilder<MessagingDb>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task Writer_persists_an_envelope_with_correlation()
    {
        await using MessagingDb db = NewDb();
        var correlation = new CorrelationStub();
        correlation.Set("corr-abc");
        var writer = new OutboxWriter(db, new JsonEventSerializer(), correlation);

        writer.Enqueue(new OrderPlacedIntegrationEvent
        {
            OrderId = Guid.NewGuid(),
            OrderNumber = "LOC-2",
            DeliveryAddress = "1 Rd",
        });

        await db.SaveChangesAsync();

        OutboxMessage message = Assert.Single(await db.Set<OutboxMessage>().ToListAsync());
        Assert.Equal("order.placed", message.EventType);
        Assert.Equal("corr-abc", message.CorrelationId);
        Assert.Equal(OutboxStatus.Pending, message.Status);
        Assert.False(string.IsNullOrWhiteSpace(message.Payload));
    }
}

public sealed class InboxTests
{
    private static MessagingDb NewDb() =>
        new(new DbContextOptionsBuilder<MessagingDb>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task Processes_an_event_once()
    {
        await using MessagingDb db = NewDb();
        var guard = new InboxGuard(db, NullLogger<InboxGuard>.Instance);
        var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid() };
        int handled = 0;

        bool first = await guard.ExecuteAsync(integrationEvent, _ =>
        {
            handled++;
            return Task.CompletedTask;
        });

        bool second = await guard.ExecuteAsync(integrationEvent, _ =>
        {
            handled++;
            return Task.CompletedTask;
        });

        Assert.True(first);
        Assert.False(second);
        Assert.Equal(1, handled);
        Assert.Equal(1, await db.Set<InboxMessage>().CountAsync());
    }

    [Fact]
    public async Task Failed_handler_does_not_mark_processed()
    {
        await using MessagingDb db = NewDb();
        var guard = new InboxGuard(db, NullLogger<InboxGuard>.Instance);
        var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid() };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            guard.ExecuteAsync(integrationEvent, _ => throw new InvalidOperationException("boom")));

        Assert.Equal(0, await db.Set<InboxMessage>().CountAsync());
    }
}

public sealed class DomainEventDispatchTests
{
    private sealed class FakeHandler : IDomainEventHandler<OrderPlacedDomainEvent>
    {
        public int Count { get; private set; }

        public Task HandleAsync(OrderPlacedDomainEvent domainEvent, CancellationToken cancellationToken = default)
        {
            Count++;
            return Task.CompletedTask;
        }
    }

    [Fact]
    public void Aggregate_collects_and_clears_events()
    {
        var clock = new Clock();
        var order = OrderEntity.Place(
            Guid.NewGuid(), Guid.NewGuid(), "LOC-3", "9 Elm St", null, 2m,
            [(Guid.NewGuid(), "Item", 10m, 1)], clock);

        Assert.Single(order.DomainEvents);
        Assert.IsType<OrderPlacedDomainEvent>(order.DomainEvents.First());

        order.ClearDomainEvents();
        Assert.Empty(order.DomainEvents);
    }

    [Fact]
    public void Order_transitions_raise_the_matching_events()
    {
        var clock = new Clock();
        var order = OrderEntity.Place(
            Guid.NewGuid(), Guid.NewGuid(), "LOC-4", "9 Elm St", null, 2m,
            [(Guid.NewGuid(), "Item", 10m, 1)], clock);
        order.ClearDomainEvents();

        order.Confirm(clock);
        Assert.IsType<OrderConfirmedDomainEvent>(Assert.Single(order.DomainEvents));
        order.ClearDomainEvents();

        order.MarkPreparing(clock);
        order.MarkReady(clock);
        Assert.IsType<OrderReadyDomainEvent>(Assert.Single(order.DomainEvents));
    }

    [Fact]
    public async Task Interceptor_invokes_registered_handlers()
    {
        await using MessagingDb db = NewDb();
        var handler = new FakeHandler();

        ServiceCollection services = new();
        services.AddSingleton<IDomainEventHandler<OrderPlacedDomainEvent>>(handler);
        await using ServiceProvider provider = services.BuildServiceProvider();

        var interceptor = new DomainEventSaveInterceptor(
            provider, NullLogger<DomainEventSaveInterceptor>.Instance);

        var clock = new Clock();
        var order = OrderEntity.Place(
            Guid.NewGuid(), Guid.NewGuid(), "LOC-5", "9 Elm St", null, 2m,
            [(Guid.NewGuid(), "Item", 10m, 1)], clock);

        await using DbContext context = new InterceptedDb(
            new DbContextOptionsBuilder<InterceptedDb>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .AddInterceptors(interceptor)
                .Options);

        var saved = OrderEntity.Place(
            Guid.NewGuid(), Guid.NewGuid(), "LOC-6", "9 Elm St", null, 2m,
            [(Guid.NewGuid(), "Item", 10m, 1)], clock);

        context.Add(saved);
        await context.SaveChangesAsync();

        Assert.Equal(1, handler.Count);
        Assert.Empty(saved.DomainEvents);
    }

    private static MessagingDb NewDb() =>
        new(new DbContextOptionsBuilder<MessagingDb>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}

/// <summary>DbContext that raises the interceptor path the same way production does.</summary>
internal sealed class InterceptedDb(DbContextOptions<InterceptedDb> options) : DbContext(options)
{
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Order owns its lines; enough mapping for the interceptor to see the aggregate.
        modelBuilder.Entity<OrderEntity>().HasKey(order => order.Id);
        modelBuilder.Entity<Locora.Order.Domain.Entities.OrderItem>().HasKey(item => item.Id);
        modelBuilder.Entity<OrderEntity>()
            .HasMany(order => order.Items)
            .WithOne()
            .HasForeignKey(item => item.OrderId);

        base.OnModelCreating(modelBuilder);
    }
}
