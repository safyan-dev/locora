using System.Net;
using System.Net.Http.Json;
using Locora.Order.Application.Features.Cart.Dtos;
using Locora.Order.Application.Features.Orders.Dtos;
using Locora.Order.Infrastructure;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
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
    public async Task Post_cart_items_blocked_for_suspended_merchant()
    {
        await _factory.SeedSuspendedStoreAsync(OrderApiFactory.StoreId);
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/cart/items",
            new AddItemBody(OrderApiFactory.ProductId, 1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_orders_blocked_for_suspended_merchant()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        await client.PostAsJsonAsync("/api/cart/items", new AddItemBody(OrderApiFactory.ProductId, 1));
        await _factory.SeedSuspendedStoreAsync(OrderApiFactory.StoreId);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/orders",
            new PlaceOrderBody("9 Elm St", null, 2.99m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_orders_confirm_blocked_for_suspended_merchant()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser);
        await _factory.SeedSuspendedStoreAsync(OrderApiFactory.StoreId);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/confirm", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_cart_items_blocked_for_closed_store()
    {
        await _factory.SeedStoreOpenStatusAsync(OrderApiFactory.StoreId, isOpen: false);
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/cart/items",
            new AddItemBody(OrderApiFactory.ProductId, 1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_orders_blocked_for_closed_store()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        await client.PostAsJsonAsync("/api/cart/items", new AddItemBody(OrderApiFactory.ProductId, 1));
        await _factory.SeedStoreOpenStatusAsync(OrderApiFactory.StoreId, isOpen: false);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/orders",
            new PlaceOrderBody("9 Elm St", null, 2.99m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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

    [Fact]
    public async Task Get_cart_returns_no_content_without_a_cart()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);

        HttpResponseMessage response = await client.GetAsync("/api/cart");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Post_cart_items_rejects_zero_quantities()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/cart/items", new AddItemBody(OrderApiFactory.ProductId, 0));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_cart_items_rejects_products_from_another_store()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        await client.PostAsJsonAsync("/api/cart/items", new AddItemBody(OrderApiFactory.ProductId, 1));

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/cart/items", new AddItemBody(OrderApiFactory.SecondProductId, 1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("cart.multiple_stores", problem?.Extensions["code"]?.ToString());

        CartDto? cart = await client.GetFromJsonAsync<CartDto>("/api/cart");
        Assert.NotNull(cart);
        Assert.Single(cart.Items);
        Assert.Equal(OrderApiFactory.ProductId, cart.Items[0].ProductId);
    }

    [Fact]
    public async Task Post_cart_items_rejects_unavailable_products()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/cart/items", new AddItemBody(OrderApiFactory.UnavailableProductId, 1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("product.unavailable", problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Post_orders_rejects_placing_without_a_cart()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/orders", new PlaceOrderBody("9 Elm St", null, 2.99m));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Post_orders_rejects_empty_carts()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        await client.PostAsJsonAsync("/api/cart/items", new AddItemBody(OrderApiFactory.ProductId, 1));
        await client.DeleteAsync("/api/cart");

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/orders", new PlaceOrderBody("9 Elm St", null, 2.99m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("cart.empty", problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Post_orders_snapshots_prices_totals_and_clears_the_cart()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        await client.PostAsJsonAsync("/api/cart/items", new AddItemBody(OrderApiFactory.ProductId, 2));

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/orders", new PlaceOrderBody("9 Elm St", "Ring twice", 2.99m));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        OrderDto? order = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(order);
        Assert.NotEmpty(order.OrderNumber);
        Assert.Equal(1, (int)order.Status);
        Assert.Equal(TestAuth.CustomerUser, order.CustomerId);
        Assert.Equal(OrderApiFactory.StoreId, order.StoreId);
        Assert.Equal(25.00m, order.Subtotal);
        Assert.Equal(2.99m, order.DeliveryFee);
        Assert.Equal(27.99m, order.TotalAmount);
        Assert.Equal("9 Elm St", order.DeliveryAddress);
        Assert.Equal("Ring twice", order.CustomerNotes);

        OrderItemDto item = Assert.Single(order.Items);
        Assert.Equal(OrderApiFactory.ProductId, item.ProductId);
        Assert.Equal("Margherita", item.ProductName);
        Assert.Equal(12.50m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(25.00m, item.LineTotal);

        HttpResponseMessage cartAfter = await client.GetAsync("/api/cart");
        Assert.Equal(HttpStatusCode.NoContent, cartAfter.StatusCode);
    }

    [Fact]
    public async Task Patch_orders_confirm_cannot_reconfirm_an_order()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser, confirmed: true);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/confirm", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_orders_reject_blocked_after_confirmation()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser, confirmed: true);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/reject", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_orders_preparing_blocked_until_confirmed()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/preparing", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_orders_ready_blocked_until_preparing()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser, confirmed: true);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/ready", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_orders_cancel_blocked_once_preparing()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser, preparing: true);
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/cancel", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_orders_cancel_allowed_while_confirmed()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser, confirmed: true);
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        OrderDto? order = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.Equal(6, (int)order!.Status);
    }
}

public class OrderApiFactory : ApiFactory<Order.API.OrderApiMarker, OrderDbContext>
{
    internal static readonly Guid StoreId = Guid.Parse("b0000000-0000-0000-0000-000000000001");
    internal static readonly Guid ProductId = Guid.Parse("b0000000-0000-0000-0000-000000000002");
    internal static readonly Guid SecondProductId = Guid.Parse("b0000000-0000-0000-0000-000000000003");
    internal static readonly Guid SecondStoreId = Guid.Parse("b0000000-0000-0000-0000-000000000004");
    internal static readonly Guid UnavailableProductId = Guid.Parse("b0000000-0000-0000-0000-000000000005");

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
        builder.UseSetting($"Order:Products:{SecondProductId}:Name", "Soda");
        builder.UseSetting($"Order:Products:{SecondProductId}:Price", "3.50");
        builder.UseSetting($"Order:Products:{SecondProductId}:StoreId", SecondStoreId.ToString());
        builder.UseSetting($"Order:Products:{SecondProductId}:IsAvailable", "true");
        builder.UseSetting($"Order:Products:{UnavailableProductId}:Name", "Sold Out Item");
        builder.UseSetting($"Order:Products:{UnavailableProductId}:Price", "7.00");
        builder.UseSetting($"Order:Products:{UnavailableProductId}:StoreId", StoreId.ToString());
        builder.UseSetting($"Order:Products:{UnavailableProductId}:IsAvailable", "false");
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

    /** Projects the owning merchant as suspended, as the merchant status consumer would. */
    internal async Task SeedSuspendedStoreAsync(Guid storeId) => await SeedAsync(context =>
    {
        var ownedStore = new Order.Domain.Entities.OwnedStore(
            storeId, TestAuth.MerchantUser.ToString());
        ownedStore.UpdateMerchantStatus(Order.Domain.Entities.OwnedMerchantStatus.Suspended);
        context.Set<Order.Domain.Entities.OwnedStore>().Add(ownedStore);

        return Task.CompletedTask;
    });

    /** Projects the store's open flag, as the store status consumers would. */
    internal async Task SeedStoreOpenStatusAsync(Guid storeId, bool isOpen) => await SeedAsync(context =>
    {
        var ownedStore = new Order.Domain.Entities.OwnedStore(
            storeId, TestAuth.MerchantUser.ToString());
        ownedStore.UpdateOpenStatus(isOpen);
        context.Set<Order.Domain.Entities.OwnedStore>().Add(ownedStore);

        return Task.CompletedTask;
    });
}
