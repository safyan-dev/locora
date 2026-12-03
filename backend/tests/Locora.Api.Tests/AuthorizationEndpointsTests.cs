using System.Net;
using System.Net.Http.Json;
using Locora.Catalog.Application.Features.Categories.Dtos;
using Locora.Merchant.Application.Features.Merchants.Dtos;
using Locora.Merchant.Domain.Enums;
using Locora.Order.Application.Features.Orders.Dtos;
using Locora.SharedKernel.Results;
using Xunit;

namespace Locora.Api.Tests;

public sealed class CatalogAuthorizationTests : IDisposable
{
    private readonly CatalogApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private sealed record CategoryBody(string Name, string? Description);

    [Fact]
    public async Task Catalog_writes_reject_anonymous_callers()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/stores/{CatalogApiFactory.OwnedStoreId}/categories",
            new CategoryBody("Mains", null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Customer)]
    [InlineData(Roles.Courier)]
    public async Task Catalog_writes_require_the_merchant_or_admin_role(string role)
    {
        HttpClient client = _factory.CreateClient(Guid.NewGuid(), role);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/stores/{CatalogApiFactory.OwnedStoreId}/categories",
            new CategoryBody("Mains", null));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Owning_merchant_can_manage_the_store_catalog()
    {
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/stores/{CatalogApiFactory.OwnedStoreId}/categories",
            new CategoryBody("Mains", "Main dishes"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CategoryDto? category = await response.Content.ReadFromJsonAsync<CategoryDto>();
        Assert.Equal("Mains", category?.Name);
    }

    [Fact]
    public async Task Admins_can_manage_any_store_catalog()
    {
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/stores/{CatalogApiFactory.OwnedStoreId}/categories",
            new CategoryBody("Admin Picks", null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Merchants_cannot_manage_stores_they_do_not_own()
    {
        var rivalStore = Guid.NewGuid();
        await _factory.SeedAsync(context =>
        {
            context.Set<Catalog.Domain.Entities.OwnedStore>().Add(
                new Catalog.Domain.Entities.OwnedStore(rivalStore, TestAuth.MerchantUser.ToString()));

            return Task.CompletedTask;
        });

        // A different merchant user: right role, wrong store.
        HttpClient client = _factory.CreateClient(Guid.NewGuid(), Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/stores/{rivalStore}/categories",
            new CategoryBody("Hostile Takeover", null));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Catalog_browsing_stays_public()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response =
            await client.GetAsync($"/api/stores/{CatalogApiFactory.OwnedStoreId}/products");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

public sealed class MerchantAuthorizationTests : IDisposable
{
    private readonly MerchantApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private sealed record MerchantBody(string Name, string Description, MerchantType MerchantType, string Email, string PhoneNumber);

    private sealed record StoreBody(string Name, string Address, double? Latitude, double? Longitude);

    private sealed record StoreStatusBody(bool IsOpen);

    private sealed record MerchantStatusBody(int Status);

    private static MerchantBody SampleMerchant(string name = "Corner Bistro") =>
        new(name, "Neighbourhood restaurant", MerchantType.Restaurant, "hi@corner.test", "+15550001");

    [Fact]
    public async Task Merchant_endpoints_reject_anonymous_callers()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage me = await client.GetAsync("/api/merchants/me");
        HttpResponseMessage create = await client.PostAsJsonAsync("/api/merchants", SampleMerchant());

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Customer)]
    [InlineData(Roles.Courier)]
    [InlineData(Roles.Admin)]
    public async Task Owner_profile_requires_the_merchant_role(string role)
    {
        await _factory.SeedActiveMerchantAsync("Someones Shop", TestAuth.MerchantUser);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, role);

        HttpResponseMessage response = await client.GetAsync("/api/merchants/me");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Merchant_role_can_read_the_own_merchant()
    {
        Guid id = await _factory.SeedActiveMerchantAsync("My Shop", TestAuth.MerchantUser);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        MerchantDto? merchant = await client.GetFromJsonAsync<MerchantDto>("/api/merchants/me");

        Assert.NotNull(merchant);
        Assert.Equal(id, merchant.Id);
    }

    [Theory]
    [InlineData(Roles.Merchant)]
    [InlineData(Roles.Admin)]
    public async Task Merchant_or_admin_can_register_merchants(string role)
    {
        HttpClient client = _factory.CreateClient(Guid.NewGuid(), role);

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/merchants", SampleMerchant());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Customer)]
    [InlineData(Roles.Merchant)]
    [InlineData(Roles.Courier)]
    public async Task Only_admins_can_change_merchant_status(string role)
    {
        Guid merchantId = await _factory.SeedActiveMerchantAsync("Platform Shop", TestAuth.MerchantUser);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, role);

        HttpResponseMessage response = await client.PatchAsJsonAsync(
            $"/api/merchants/{merchantId}/status",
            new MerchantStatusBody(3));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admins_can_change_merchant_status()
    {
        Guid merchantId = await _factory.SeedActiveMerchantAsync("Reviewed Shop");
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage response = await client.PatchAsJsonAsync(
            $"/api/merchants/{merchantId}/status",
            new MerchantStatusBody(3));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        MerchantDto? merchant = await response.Content.ReadFromJsonAsync<MerchantDto>();
        Assert.Equal(3, (int)merchant!.Status);
    }

    [Fact]
    public async Task Merchants_cannot_manage_another_merchants_business()
    {
        var rivalOwner = Guid.NewGuid();
        Guid merchantId = await _factory.SeedActiveMerchantAsync("Rival Kitchen", rivalOwner);
        Guid storeId = await _factory.SeedStoreAsync(merchantId, "Rival Branch");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage updateMerchant = await client.PutAsJsonAsync(
            $"/api/merchants/{merchantId}",
            SampleMerchant("Hijacked"));
        HttpResponseMessage createStore = await client.PostAsJsonAsync(
            $"/api/merchants/{merchantId}/stores",
            new StoreBody("Rogue", "1 Rogue St", null, null));
        HttpResponseMessage storeStatus = await client.PatchAsJsonAsync(
            $"/api/stores/{storeId}/status",
            new StoreStatusBody(true));

        Assert.Equal(HttpStatusCode.Forbidden, updateMerchant.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, createStore.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, storeStatus.StatusCode);
    }

    [Fact]
    public async Task Owner_can_manage_the_own_business()
    {
        Guid merchantId = await _factory.SeedActiveMerchantAsync("My Kitchen", TestAuth.MerchantUser);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PutAsJsonAsync(
            $"/api/merchants/{merchantId}",
            SampleMerchant("Renamed Kitchen"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        MerchantDto? merchant = await response.Content.ReadFromJsonAsync<MerchantDto>();
        Assert.Equal("Renamed Kitchen", merchant?.Name);
    }

    [Fact]
    public async Task Merchant_browsing_stays_public()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/merchants");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

public sealed class OrderAuthorizationTests : IDisposable
{
    private readonly OrderApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private sealed record AddItemBody(Guid ProductId, int Quantity);

    private sealed record PlaceOrderBody(string DeliveryAddress, string? CustomerNotes, decimal DeliveryFee);

    [Fact]
    public async Task Order_endpoints_reject_anonymous_callers()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage myOrders = await client.GetAsync("/api/orders/my");
        HttpResponseMessage place = await client.PostAsJsonAsync(
            "/api/orders",
            new PlaceOrderBody("9 Elm St", null, 2.99m));

        Assert.Equal(HttpStatusCode.Unauthorized, myOrders.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, place.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Merchant)]
    [InlineData(Roles.Courier)]
    [InlineData(Roles.Admin)]
    public async Task Shopping_requires_the_customer_role(string role)
    {
        HttpClient client = _factory.CreateClient(Guid.NewGuid(), role);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/cart/items",
            new AddItemBody(OrderApiFactory.ProductId, 1));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Customers_can_shop()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/cart/items",
            new AddItemBody(OrderApiFactory.ProductId, 1));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Customer)]
    [InlineData(Roles.Merchant)]
    [InlineData(Roles.Courier)]
    public async Task Only_admins_can_list_platform_wide_orders(string role)
    {
        HttpClient client = _factory.CreateClient(Guid.NewGuid(), role);

        HttpResponseMessage response = await client.GetAsync("/api/orders");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admins_can_list_platform_wide_orders()
    {
        await _factory.SeedOrderAsync(TestAuth.CustomerUser);
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        PagedResult<OrderSummaryDto>? page =
            await client.GetFromJsonAsync<PagedResult<OrderSummaryDto>>("/api/orders");

        Assert.NotNull(page);
        Assert.NotEmpty(page.Items);
    }

    [Fact]
    public async Task Order_details_are_visible_only_to_their_participants()
    {
        var customerId = Guid.NewGuid();
        Guid orderId = await _factory.SeedOrderAsync(customerId);

        HttpClient customer = _factory.CreateClient(customerId, Roles.Customer);
        HttpClient rivalCustomer = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        HttpClient storeOwner = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);
        HttpClient rivalMerchant = _factory.CreateClient(Guid.NewGuid(), Roles.Merchant);
        HttpClient courier = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);
        HttpClient admin = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        Assert.Equal(HttpStatusCode.OK, (await customer.GetAsync($"/api/orders/{orderId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await rivalCustomer.GetAsync($"/api/orders/{orderId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await storeOwner.GetAsync($"/api/orders/{orderId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await rivalMerchant.GetAsync($"/api/orders/{orderId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await courier.GetAsync($"/api/orders/{orderId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/orders/{orderId}")).StatusCode);
    }

    [Fact]
    public async Task Store_orders_are_scoped_to_the_owning_merchant()
    {
        await _factory.SeedOrderAsync(TestAuth.CustomerUser);

        HttpClient owner = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);
        HttpClient rival = _factory.CreateClient(Guid.NewGuid(), Roles.Merchant);
        HttpClient courier = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);
        HttpClient admin = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        Assert.Equal(
            HttpStatusCode.OK,
            (await owner.GetAsync($"/api/stores/{OrderApiFactory.StoreId}/orders")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await rival.GetAsync($"/api/stores/{OrderApiFactory.StoreId}/orders")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await courier.GetAsync($"/api/stores/{OrderApiFactory.StoreId}/orders")).StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await admin.GetAsync($"/api/stores/{OrderApiFactory.StoreId}/orders")).StatusCode);
    }

    [Fact]
    public async Task Merchants_cannot_transition_orders_of_stores_they_do_not_own()
    {
        Guid orderId = await _factory.SeedOrderAsync(TestAuth.CustomerUser);
        HttpClient client = _factory.CreateClient(Guid.NewGuid(), Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsync($"/api/orders/{orderId}/confirm", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}

public sealed class DeliveryAuthorizationTests : IDisposable
{
    private readonly DeliveryApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private sealed record CreateDeliveryBody(Guid OrderId, string PickupAddress, string DeliveryAddress);

    [Fact]
    public async Task Delivery_endpoints_reject_anonymous_callers()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage me = await client.GetAsync("/api/couriers/me");
        HttpResponseMessage delivery = await client.GetAsync($"/api/deliveries/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, delivery.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Customer)]
    [InlineData(Roles.Merchant)]
    [InlineData(Roles.Admin)]
    public async Task Courier_profile_requires_the_courier_role(string role)
    {
        await _factory.SeedCourierAsync(TestAuth.CourierUser);
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, role);

        HttpResponseMessage response = await client.GetAsync("/api/couriers/me");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Courier_role_can_manage_the_own_profile()
    {
        await _factory.SeedCourierAsync(TestAuth.CourierUser);
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);

        HttpResponseMessage response = await client.GetAsync("/api/couriers/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Courier)]
    [InlineData(Roles.Merchant)]
    public async Task Dispatch_endpoints_require_the_admin_role(string role)
    {
        HttpClient client = _factory.CreateClient(Guid.NewGuid(), role);

        HttpResponseMessage create = await client.PostAsJsonAsync(
            "/api/deliveries",
            new CreateDeliveryBody(Guid.NewGuid(), "Kitchen", "Customer"));
        HttpResponseMessage couriers = await client.GetAsync("/api/couriers");

        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, couriers.StatusCode);
    }

    [Fact]
    public async Task Admins_can_dispatch_and_list_couriers()
    {
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage create = await client.PostAsJsonAsync(
            "/api/deliveries",
            new CreateDeliveryBody(Guid.NewGuid(), "Kitchen", "Customer"));
        HttpResponseMessage couriers = await client.GetAsync("/api/couriers");

        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        Assert.Equal(HttpStatusCode.OK, couriers.StatusCode);
    }

    [Fact]
    public async Task Couriers_cannot_progress_deliveries_assigned_to_other_couriers()
    {
        // The acting courier must have a profile, otherwise the request stops at
        // courier-not-found before the assignment check.
        await _factory.SeedCourierAsync(TestAuth.CourierUser);
        Guid deliveryId = await _factory.SeedAssignedDeliveryAsync(Guid.NewGuid());
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);

        HttpResponseMessage response = await client.PatchAsync($"/api/deliveries/{deliveryId}/pickup", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Assigned_couriers_can_progress_their_own_deliveries()
    {
        Guid deliveryId = await _factory.SeedAssignedDeliveryAsync(TestAuth.CourierUser);
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);

        HttpResponseMessage response = await client.PatchAsync($"/api/deliveries/{deliveryId}/pickup", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Customers_can_track_only_their_own_deliveries()
    {
        var orderId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        Guid deliveryId = await _factory.SeedDeliveryAsync(orderId);
        await _factory.SeedAsync(context =>
        {
            context.Set<Delivery.Domain.Entities.OwnedOrder>().Add(
                new Delivery.Domain.Entities.OwnedOrder(orderId, customerId));

            return Task.CompletedTask;
        });

        HttpClient customer = _factory.CreateClient(customerId, Roles.Customer);
        HttpClient rival = _factory.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        HttpClient admin = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage byId = await customer.GetAsync($"/api/deliveries/{deliveryId}");
        HttpResponseMessage byOrder = await customer.GetAsync($"/api/orders/{orderId}/delivery");

        Assert.Equal(HttpStatusCode.OK, byId.StatusCode);
        Assert.Equal(HttpStatusCode.OK, byOrder.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await rival.GetAsync($"/api/deliveries/{deliveryId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/deliveries/{deliveryId}")).StatusCode);
    }
}
