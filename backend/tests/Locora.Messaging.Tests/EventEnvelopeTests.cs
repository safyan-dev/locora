using System.Text.Json;
using System.Text.Json.Nodes;
using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Catalog;
using Locora.BuildingBlocks.Contracts.Delivery;
using Locora.BuildingBlocks.Contracts.Merchant;
using Locora.BuildingBlocks.Contracts.Order;
using Locora.BuildingBlocks.Messaging.Outbox;
using Locora.BuildingBlocks.Messaging.Serialization;
using Locora.SharedKernel.Abstractions.Correlation;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Locora.Messaging.Tests;

public sealed class EventEnvelopeTests
{
    private static MessagingDb NewDb() =>
        new(new DbContextOptionsBuilder<MessagingDb>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public void Serialized_events_carry_the_full_envelope()
    {
        var serializer = new JsonEventSerializer();
        var integrationEvent = new OrderPlacedIntegrationEvent
        {
            OrderId = Guid.NewGuid(),
            TotalAmount = 27.99m,
            CorrelationId = "corr-1",
            CausationId = Guid.NewGuid(),
        };

        string payload = serializer.Serialize(integrationEvent);

        JsonObject json = JsonNode.Parse(payload)!.AsObject();
        Assert.Equal(integrationEvent.EventId.ToString(), json["eventId"]!.GetValue<string>());
        Assert.Equal("order.placed", json["eventType"]!.GetValue<string>());
        Assert.Equal("corr-1", json["correlationId"]!.GetValue<string>());
        Assert.Equal(integrationEvent.CausationId.ToString(), json["causationId"]!.GetValue<string>());
        Assert.Equal(1, json["eventVersion"]!.GetValue<int>());
        Assert.Equal(27.99m, json["totalAmount"]!.GetValue<decimal>());
        Assert.NotNull(json["occurredAt"]);
    }

    [Theory]
    [InlineData("merchant")]
    [InlineData("order")]
    [InlineData("catalog")]
    [InlineData("delivery")]
    public void Round_trips_events_from_every_service(string service)
    {
        var serializer = new JsonEventSerializer();
        IIntegrationEvent original = service switch
        {
            "merchant" => new MerchantCreatedIntegrationEvent
            {
                MerchantId = Guid.NewGuid(),
                OwnerId = "owner-1",
                Name = "Bistro",
                MerchantType = 1,
                CorrelationId = "c",
            },
            "order" => new OrderPlacedIntegrationEvent
            {
                OrderId = Guid.NewGuid(),
                OrderNumber = "LOC-1",
                TotalAmount = 9.99m,
                CorrelationId = "c",
            },
            "catalog" => new ProductCreatedIntegrationEvent
            {
                ProductId = Guid.NewGuid(),
                StoreId = Guid.NewGuid(),
                CategoryId = Guid.NewGuid(),
                Name = "Espresso",
                Price = 3.20m,
                CorrelationId = "c",
            },
            _ => new DeliveryCompletedIntegrationEvent
            {
                DeliveryId = Guid.NewGuid(),
                OrderId = Guid.NewGuid(),
                CorrelationId = "c",
            },
        };

        IIntegrationEvent restored = serializer.Deserialize(serializer.Serialize(original), original.EventType);

        Assert.Equal(original.GetType(), restored.GetType());
        Assert.Equal(original.EventId, restored.EventId);
        Assert.Equal(original.EventType, restored.EventType);
        Assert.Equal(original.CorrelationId, restored.CorrelationId);
        Assert.Equal(original.CausationId, restored.CausationId);
        Assert.Equal(original.EventVersion, restored.EventVersion);
    }

    [Fact]
    public void Routing_keys_match_the_declared_topology()
    {
        Assert.Equal(MessagingTopology.RoutingKeys.MerchantCreated, new MerchantCreatedIntegrationEvent().EventType);
        Assert.Equal(MessagingTopology.RoutingKeys.OrderPlaced, new OrderPlacedIntegrationEvent().EventType);
        Assert.Equal(
            MessagingTopology.RoutingKeys.ProductAvailabilityChanged,
            new ProductAvailabilityChangedIntegrationEvent().EventType);
        Assert.Equal(MessagingTopology.RoutingKeys.DeliveryCompleted, new DeliveryCompletedIntegrationEvent().EventType);
        Assert.Equal("local-commerce.events", MessagingTopology.Exchange);
        Assert.Equal("local-commerce.events.dlx", MessagingTopology.DeadLetterExchange);
    }

    [Fact]
    public async Task Outbox_rows_carry_every_envelope_field()
    {
        await using MessagingDb db = NewDb();
        var correlation = new CorrelationStub();
        correlation.Set("corr-xyz");
        var writer = new OutboxWriter(db, new JsonEventSerializer(), correlation);

        var causation = Guid.NewGuid();
        var integrationEvent = new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid(), CausationId = causation };
        writer.Enqueue(integrationEvent);
        await db.SaveChangesAsync();

        OutboxMessage row = Assert.Single(await db.Set<OutboxMessage>().ToListAsync());
        Assert.Equal(integrationEvent.EventId, row.EventId);
        Assert.Equal("order.placed", row.EventType);
        Assert.Equal(integrationEvent.OccurredAt, row.OccurredAt);
        Assert.Equal("corr-xyz", row.CorrelationId);
        Assert.Equal(causation, row.CausationId);
        Assert.Equal(OutboxStatus.Pending, row.Status);
        Assert.Null(row.ProcessedAt);

        var serializer = new JsonEventSerializer();
        IIntegrationEvent restored = serializer.Deserialize(row.Payload, row.EventType);
        Assert.Equal(integrationEvent.EventId, restored.EventId);
    }

    [Fact]
    public async Task Outbox_rows_fall_back_to_the_ambient_causation()
    {
        await using MessagingDb db = NewDb();
        var correlation = new CorrelationStub();
        var causation = Guid.NewGuid();
        correlation.Set("corr-amb", causation.ToString());
        var writer = new OutboxWriter(db, new JsonEventSerializer(), correlation);

        writer.Enqueue(new OrderPlacedIntegrationEvent { OrderId = Guid.NewGuid() });
        await db.SaveChangesAsync();

        OutboxMessage row = Assert.Single(await db.Set<OutboxMessage>().ToListAsync());
        Assert.Equal("corr-amb", row.CorrelationId);
        Assert.Equal(causation, row.CausationId);
    }
}
