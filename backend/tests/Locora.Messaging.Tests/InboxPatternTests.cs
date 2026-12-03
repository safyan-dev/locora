using Locora.BuildingBlocks.Contracts.Order;
using Locora.BuildingBlocks.Messaging.Inbox;
using Locora.BuildingBlocks.Messaging.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Locora.Messaging.Tests;

/// <summary>
/// DbContext with the inbox plus a business table, so the guard's atomic commit can be
/// observed the way production consumers experience it.
/// </summary>
internal sealed class GuardDb(DbContextOptions<GuardDb> options) : DbContext(options)
{
    public DbSet<GuardedOrder> GuardedOrders => Set<GuardedOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyInbox();
        modelBuilder.Entity<GuardedOrder>(entity =>
        {
            entity.ToTable("guarded_orders");
            entity.HasKey(order => order.Id);
        });

        base.OnModelCreating(modelBuilder);
    }
}

internal sealed class GuardedOrder
{
    public Guid Id { get; init; }

    public Guid EventId { get; init; }

    public string OrderNumber { get; init; } = string.Empty;
}

public sealed class InboxPatternTests
{
    private static GuardDb NewDb(string databaseName) =>
        new(new DbContextOptionsBuilder<GuardDb>().UseInMemoryDatabase(databaseName).Options);

    private static GuardDb NewDb() => NewDb(Guid.NewGuid().ToString());

    [Fact]
    public async Task Guard_persists_the_received_event_id()
    {
        await using GuardDb db = NewDb();
        var guard = new InboxGuard(db, NullLogger<InboxGuard>.Instance);
        var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid() };

        bool processed = await guard.ExecuteAsync(integrationEvent, _ => Task.CompletedTask);

        Assert.True(processed);
        InboxMessage row = Assert.Single(await db.Set<InboxMessage>().ToListAsync());
        Assert.Equal(integrationEvent.EventId, row.EventId);
        Assert.Equal("order.placed", row.EventType);
        Assert.Equal(InboxStatus.Processed, row.Status);
        Assert.NotNull(row.ProcessedAt);
    }

    [Fact]
    public async Task Guard_commits_inbox_and_business_changes_atomically()
    {
        await using GuardDb db = NewDb();
        var guard = new InboxGuard(db, NullLogger<InboxGuard>.Instance);
        var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid(), OrderNumber = "LOC-9" };

        await guard.ExecuteAsync(integrationEvent, cancellationToken =>
        {
            db.Add(new GuardedOrder
            {
                Id = Guid.NewGuid(),
                EventId = integrationEvent.EventId,
                OrderNumber = integrationEvent.OrderNumber,
            });

            return Task.CompletedTask;
        });

        Assert.Equal(1, await db.Set<InboxMessage>().CountAsync());
        GuardedOrder business = Assert.Single(await db.GuardedOrders.ToListAsync());
        Assert.Equal("LOC-9", business.OrderNumber);
        Assert.Equal(integrationEvent.EventId, business.EventId);
    }

    [Fact]
    public async Task Failed_handlers_commit_neither_inbox_nor_business_changes()
    {
        await using GuardDb db = NewDb();
        var guard = new InboxGuard(db, NullLogger<InboxGuard>.Instance);
        var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid() };

        await Assert.ThrowsAsync<InvalidOperationException>(() => guard.ExecuteAsync(
            integrationEvent,
            cancellationToken =>
            {
                db.Add(new GuardedOrder { Id = Guid.NewGuid(), EventId = integrationEvent.EventId });
                throw new InvalidOperationException("handler exploded");
            }));

        Assert.Equal(0, await db.Set<InboxMessage>().CountAsync());
        Assert.Equal(0, await db.GuardedOrders.CountAsync());
    }
}
