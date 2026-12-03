using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Catalog;
using Locora.BuildingBlocks.Contracts.Delivery;
using Locora.BuildingBlocks.Contracts.Merchant;
using Locora.BuildingBlocks.Contracts.Order;
using Locora.BuildingBlocks.Messaging.Outbox;
using Locora.BuildingBlocks.Messaging.Serialization;
using Locora.Merchant.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Locora.Api.Tests;

/// <summary>
/// Drives the real API hosts and reads their outbox tables, so the domain events raised by
/// each business operation are verified to have produced the matching integration event in
/// the same commit as the business change.
/// </summary>
public sealed class OutboxIntegrationTests
{
    [Fact]
    public async Task Merchant_creation_enqueues_the_merchant_created_event()
    {
        using MerchantApiFactory factory = new();
        HttpClient client = factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);
        client.DefaultRequestHeaders.Add("X-Correlation-Id", "corr-api-merchant");

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/merchants", new
        {
            name = "Corner Bistro",
            description = "Neighbourhood restaurant",
            merchantType = (int)MerchantType.Restaurant,
            email = "hi@corner.test",
            phoneNumber = "+15550001",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        List<OutboxMessage> rows = await ReadOutboxAsync(factory);

        OutboxMessage row = Assert.Single(rows);
        Assert.Equal("merchant.created", row.EventType);
        Assert.Equal("corr-api-merchant", row.CorrelationId);
        Assert.NotEqual(Guid.Empty, row.EventId);

        var serializer = new JsonEventSerializer();
        MerchantCreatedIntegrationEvent created = Assert.IsType<MerchantCreatedIntegrationEvent>(
            serializer.Deserialize(row.Payload, row.EventType));
        Assert.Equal("Corner Bistro", created.Name);
        Assert.Equal(TestAuth.MerchantUser.ToString(), created.OwnerId);
    }

    [Fact]
    public async Task Merchant_status_changes_enqueue_the_status_changed_event()
    {
        using MerchantApiFactory factory = new();
        Guid merchantId = await factory.SeedActiveMerchantAsync("Reviewed Shop");
        int rowsBefore = (await ReadOutboxAsync(factory)).Count;
        HttpClient client = factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage response = await client.PatchAsJsonAsync(
            $"/api/merchants/{merchantId}/status", new { status = 3 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        List<OutboxMessage> rows = await ReadOutboxAsync(factory);

        OutboxMessage row = Assert.Single(rows.Skip(rowsBefore));
        Assert.Equal("merchant.status-changed", row.EventType);

        var serializer = new JsonEventSerializer();
        MerchantStatusChangedIntegrationEvent changed = Assert.IsType<MerchantStatusChangedIntegrationEvent>(
            serializer.Deserialize(row.Payload, row.EventType));
        Assert.Equal(merchantId, changed.MerchantId);
        Assert.Equal(3, changed.Status);
    }

    [Fact]
    public async Task Order_placement_enqueues_the_order_placed_event_with_the_order_totals()
    {
        using OrderApiFactory factory = new();
        HttpClient client = factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        await client.PostAsJsonAsync("/api/cart/items", new { productId = OrderApiFactory.ProductId, quantity = 2 });

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/orders", new
        {
            deliveryAddress = "9 Elm St",
            customerNotes = "Ring twice",
            deliveryFee = 2.99m,
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        List<OutboxMessage> rows = await ReadOutboxAsync(factory);

        OutboxMessage row = Assert.Single(rows);
        Assert.Equal("order.placed", row.EventType);

        var serializer = new JsonEventSerializer();
        OrderPlacedIntegrationEvent placed = Assert.IsType<OrderPlacedIntegrationEvent>(
            serializer.Deserialize(row.Payload, row.EventType));
        Assert.Equal(OrderApiFactory.StoreId, placed.StoreId);
        Assert.Equal(27.99m, placed.TotalAmount);
    }

    [Fact]
    public async Task Order_confirmation_enqueues_the_order_confirmed_event()
    {
        using OrderApiFactory factory = new();
        Guid orderId = await factory.SeedOrderAsync(TestAuth.CustomerUser);
        int rowsBefore = (await ReadOutboxAsync(factory)).Count;
        HttpClient client = factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/confirm", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        List<OutboxMessage> rows = await ReadOutboxAsync(factory);

        OutboxMessage row = Assert.Single(rows.Skip(rowsBefore));
        Assert.Equal("order.confirmed", row.EventType);

        var serializer = new JsonEventSerializer();
        OrderConfirmedIntegrationEvent confirmed = Assert.IsType<OrderConfirmedIntegrationEvent>(
            serializer.Deserialize(row.Payload, row.EventType));
        Assert.Equal(orderId, confirmed.OrderId);
    }

    [Fact]
    public async Task Product_creation_enqueues_the_product_created_event()
    {
        using CatalogApiFactory factory = new();
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await factory.SeedCategoryAsync(storeId, "Food");
        HttpClient client = factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/stores/{storeId}/products",
            new { categoryId, name = "Margherita", description = "Tomato and basil", price = 12.50m, imageUrl = (string?)null });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        List<OutboxMessage> rows = await ReadOutboxAsync(factory);

        OutboxMessage row = Assert.Single(rows);
        Assert.Equal("catalog.product-created", row.EventType);

        var serializer = new JsonEventSerializer();
        ProductCreatedIntegrationEvent created = Assert.IsType<ProductCreatedIntegrationEvent>(
            serializer.Deserialize(row.Payload, row.EventType));
        Assert.Equal("Margherita", created.Name);
        Assert.Equal(12.50m, created.Price);
        Assert.Equal(storeId, created.StoreId);
    }

    [Fact]
    public async Task Courier_assignment_enqueues_the_delivery_assigned_event()
    {
        using DeliveryApiFactory factory = new();
        Guid courierId = await factory.SeedCourierAsync(TestAuth.CourierUser);
        Guid deliveryId = await factory.SeedDeliveryAsync();
        HttpClient client = factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/deliveries/{deliveryId}/assign", new { courierId });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        List<OutboxMessage> rows = await ReadOutboxAsync(factory);

        OutboxMessage row = Assert.Single(rows);
        Assert.Equal("delivery.assigned", row.EventType);

        var serializer = new JsonEventSerializer();
        DeliveryAssignedIntegrationEvent assigned = Assert.IsType<DeliveryAssignedIntegrationEvent>(
            serializer.Deserialize(row.Payload, row.EventType));
        Assert.Equal(deliveryId, assigned.DeliveryId);
        Assert.Equal(courierId, assigned.CourierId);
    }

    [Fact]
    public async Task Failed_business_operations_leave_no_outbox_rows_behind()
    {
        using OrderApiFactory factory = new();
        Guid orderId = await factory.SeedOrderAsync(TestAuth.CustomerUser, confirmed: true);
        int rowsBefore = (await ReadOutboxAsync(factory)).Count;
        HttpClient client = factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/confirm", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(rowsBefore, (await ReadOutboxAsync(factory)).Count);
    }

    private static async Task<List<OutboxMessage>> ReadOutboxAsync<TProgram, TContext>(
        ApiFactory<TProgram, TContext> factory)
        where TProgram : class
        where TContext : DbContext
    {
        List<OutboxMessage> rows = [];

        await factory.SeedAsync(async context =>
        {
            rows.AddRange(await context.Set<OutboxMessage>().ToListAsync());
        });

        return rows;
    }
}
