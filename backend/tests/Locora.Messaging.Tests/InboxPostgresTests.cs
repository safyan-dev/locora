using Locora.BuildingBlocks.Contracts.Order;
using Locora.BuildingBlocks.Messaging.Inbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Locora.Messaging.Tests;

/// <summary>
/// The InMemory provider does not enforce the unique index on the inbox EventId, so the
/// racing-consumer guarantee is verified against PostgreSQL, which production runs on.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class InboxPostgresTests(PostgresFixture fixture)
{
    private readonly PostgresFixture _fixture = fixture;

    private GuardDb NewDb() =>
        new(new DbContextOptionsBuilder<GuardDb>().UseNpgsql(_fixture.ConnectionString).Options);

    [Fact]
    public async Task Concurrent_duplicate_deliveries_persist_only_one_business_record()
    {
        await using GuardDb db = NewDb();
        await db.Database.EnsureCreatedAsync();

        var integrationEvent = new OrderPlacedIntegrationEvent
        {
            OrderId = Guid.NewGuid(),
            OrderNumber = "LOC-RACE",
        };

        // Five concurrent deliveries of the same event, each through its own context, as if
        // racing consumer instances. The unique index on the inbox EventId makes every
        // loser's save fail atomically, so no duplicate business record survives.
        string[] outcomes = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Task.Run(async () =>
        {
            await using GuardDb scoped = NewDb();
            var guard = new InboxGuard(scoped, NullLogger<InboxGuard>.Instance);

            try
            {
                bool processed = await guard.ExecuteAsync(integrationEvent, cancellationToken =>
                {
                    scoped.Add(new GuardedOrder
                    {
                        Id = Guid.NewGuid(),
                        EventId = integrationEvent.EventId,
                        OrderNumber = integrationEvent.OrderNumber,
                    });

                    return Task.CompletedTask;
                });

                return processed ? "processed" : "skipped";
            }
            catch (Exception)
            {
                // The unique inbox index rejected the duplicate commit.
                return "rejected";
            }
        })));

        await using GuardDb verify = NewDb();
        List<GuardedOrder> businessRows = await verify.GuardedOrders.ToListAsync();
        List<InboxMessage> processed = await verify.Set<InboxMessage>()
            .Where(row => row.Status == InboxStatus.Processed)
            .ToListAsync();

        Assert.Equal(1, outcomes.Count(outcome => outcome == "processed"));
        Assert.Single(businessRows);
        Assert.Equal("LOC-RACE", businessRows[0].OrderNumber);
        Assert.Single(processed);
    }
}
