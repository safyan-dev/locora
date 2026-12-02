using System.Net;
using System.Net.Http.Json;
using Locora.Order.Application.Features.Cart.Dtos;
using Locora.Order.Application.Features.Orders.Dtos;
using Locora.Order.Infrastructure;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Hosting;
using Xunit;
using CartEntity = Locora.Order.Domain.Entities.Cart;
using OrderEntity = Locora.Order.Domain.Entities.Order;

namespace Locora.Api.Tests;

public sealed class OrderEndpointsTests : IDisposable
{
    private readonly OrderApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private sealed record AddItemBody(Guid ProductId, int Quantity);

    private sealed record QuantityBody(int Quantity);

    private sealed record PlaceOrderBody(string DeliveryAddress, string? CustomerNotes, decimal DeliveryFee);

    [Fact]
    public async Task Post_cart_items_adds_item()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/cart/items",
            new AddItemBody(OrderApiFactory.ProductId, 2));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CartDto? cart = await response.Content.ReadFromJsonAsync<CartDto>();
        Assert.Single(cart!.Items);
    }

    [Fact]
    public async Task Get_cart_returns_current_customer_cart()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        await client.PostAsJsonAsync("/api/cart/items", new AddItemBody(OrderApiFactory.ProductId, 1));

        CartDto? cart = await client.GetFromJsonAsync<CartDto>("/api/cart");

        Assert.NotNull(cart);
        Assert.Equal(TestAuth.CustomerUser, cart.CustomerId);
    }

    [Fact]
    public async Task Patch_cart_item_updates_quantity()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        CartDto cart = (await (await client.PostAsJsonAsync(
            "/api/cart/items", new AddItemBody(OrderApiFactory.ProductId, 1)))
            .Content.ReadFromJsonAsync<CartDto>())!;

        HttpResponseMessage response = await client.PatchAsJsonAsync(
            $"/api/cart/items/{cart.Items[0].Id}",
            new QuantityBody(5));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CartDto? updated = await response.Content.ReadFromJsonAsync<CartDto>();
        Assert.Equal(5, updated!.Items[0].Quantity);
    }

    [Fact]
    public async Task Delete_cart_item_removes_item()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        CartDto cart = (await (await client.PostAsJsonAsync(
            "/api/cart/items", new AddItemBody(OrderApiFactory.ProductId, 1)))
            .Content.ReadFromJsonAsync<CartDto>())!;

        HttpResponseMessage response = await client.DeleteAsync($"/api/cart/items/{cart.Items[0].Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CartDto? emptied = await response.Content.ReadFromJsonAsync<CartDto>();
        Assert.Empty(emptied!.Items);
    }

    [Fact]
    public async Task Delete_cart_clears_cart()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        await client.PostAsJsonAsync("/api/cart/items", new AddItemBody(OrderApiFactory.ProductId, 2));

        HttpResponseMessage response = await client.DeleteAsync("/api/cart");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CartDto? cleared = await response.Content.ReadFromJsonAsync<CartDto>();
        Assert.Empty(cleared!.Items);
    }

    [Fact]
    public async Task Post_orders_places_order_from_cart()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        await client.PostAsJsonAsync("/api/cart/items", new AddItemBody(OrderApiFactory.ProductId, 2));

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/orders",
            new PlaceOrderBody("9 Elm St", "Ring twice", 2.99m));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        OrderDto? order = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(order);
        Assert.Equal(2, order.Items[0].Quantity);
        Assert.Equal(27.99m, order.TotalAmount);
    }

    [Fact]
    public async Task Get_orders_by_id_returns_order()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser);
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);

        OrderDto? order = await client.GetFromJsonAsync<OrderDto>($"/api/orders/{orderId}");

        Assert.NotNull(order);
        Assert.Equal(orderId, order.Id);
    }

    [Fact]
    public async Task Get_orders_my_lists_customer_orders()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser);
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);

        PagedResult<OrderSummaryDto>? page =
            await client.GetFromJsonAsync<PagedResult<OrderSummaryDto>>("/api/orders/my");

        Assert.NotNull(page);
        Assert.Contains(page.Items, order => order.Id == orderId);
    }

    [Fact]
    public async Task Get_store_orders_lists_store_orders()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        PagedResult<OrderSummaryDto>? page = await client.GetFromJsonAsync<PagedResult<OrderSummaryDto>>(
            $"/api/stores/{OrderApiFactory.StoreId}/orders");

        Assert.NotNull(page);
        Assert.Contains(page.Items, order => order.Id == orderId);
    }

    [Fact]
    public async Task Patch_orders_confirm_accepts_order()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/confirm", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        OrderDto? order = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.Equal(2, (int)order!.Status);
    }

    [Fact]
    public async Task Patch_orders_reject_declines_order()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/reject", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        OrderDto? order = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.Equal(3, (int)order!.Status);
    }

    [Fact]
    public async Task Patch_orders_preparing_marks_preparing()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser, confirmed: true);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/preparing", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        OrderDto? order = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.Equal(4, (int)order!.Status);
    }

    [Fact]
    public async Task Patch_orders_ready_marks_ready()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser, preparing: true);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/ready", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        OrderDto? order = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.Equal(5, (int)order!.Status);
    }

    [Fact]
    public async Task Patch_orders_cancel_cancels_customer_order()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser);
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        OrderDto? order = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.Equal(6, (int)order!.Status);
    }
}

public sealed class OrderApiFactory : ApiFactory<Order.API.OrderApiMarker, OrderDbContext>
{
    internal static readonly Guid StoreId = Guid.Parse("b0000000-0000-0000-0000-000000000001");
    internal static readonly Guid ProductId = Guid.Parse("b0000000-0000-0000-0000-000000000002");

    private readonly TestClock _clock = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        // Store ownership and product data live in other services; configure them here.
        builder.UseSetting($"Order:StoreOwners:{StoreId}", TestAuth.MerchantUser.ToString());
        builder.UseSetting($"Order:Products:{ProductId}:Name", "Margherita");
        builder.UseSetting($"Order:Products:{ProductId}:Price", "12.50");
        builder.UseSetting($"Order:Products:{ProductId}:StoreId", StoreId.ToString());
        builder.UseSetting($"Order:Products:{ProductId}:IsAvailable", "true");
    }

    internal async Task<Guid> SeedOrderAsync(
        Guid customerId,
        bool confirmed = false,
        bool preparing = false)
    {
        Guid id = Guid.Empty;

        await SeedAsync(context =>
        {
            var order = OrderEntity.Place(
                customerId,
                StoreId,
                $"LOC-TEST-{Guid.NewGuid():N}"[..20],
                "1 Seeded Rd",
                null,
                2.99m,
                [(ProductId, "Margherita", 12.50m, 1)],
                _clock);

            if (confirmed || preparing)
            {
                order.Confirm(_clock);
            }

            if (preparing)
            {
                order.MarkPreparing(_clock);
            }

            id = order.Id;
            context.Orders.Add(order);

            return Task.CompletedTask;
        });

        return id;
    }
}
