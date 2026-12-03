using System.Net;
using System.Net.Http.Json;
using Locora.Merchant.Application.Features.Merchants.Dtos;
using Locora.Merchant.Application.Features.Stores.Dtos;
using Locora.Merchant.Domain.Enums;
using Locora.Merchant.Infrastructure;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;
using MerchantEntity = Locora.Merchant.Domain.Entities.Merchant;
using StoreEntity = Locora.Merchant.Domain.Entities.Store;

namespace Locora.Api.Tests;

public sealed class MerchantEndpointsTests : IDisposable
{
    private readonly MerchantApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private sealed record MerchantBody(string Name, string Description, MerchantType MerchantType, string Email, string PhoneNumber);

    private sealed record StoreBody(string Name, string Address, double? Latitude, double? Longitude);

    private sealed record StatusBody(bool IsOpen);

    private sealed record MerchantStatusBody(int Status);

    private static MerchantBody SampleMerchant(string name = "Corner Bistro") =>
        new(name, "Neighbourhood restaurant", MerchantType.Restaurant, "hi@corner.test", "+15550001");

    [Fact]
    public async Task Post_merchants_creates_merchant_for_authenticated_owner()
    {
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/merchants", SampleMerchant());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        MerchantDto? created = await response.Content.ReadFromJsonAsync<MerchantDto>();
        Assert.NotNull(created);
        Assert.Equal(TestAuth.MerchantUser.ToString(), created.OwnerId);
    }

    [Fact]
    public async Task Get_merchants_returns_paged_active_merchants()
    {
        await _factory.SeedActiveMerchantAsync("Active Shop");
        HttpClient client = _factory.CreateClient();

        PagedResult<MerchantDto>? page =
            await client.GetFromJsonAsync<PagedResult<MerchantDto>>("/api/merchants");

        Assert.NotNull(page);
        Assert.Contains(page.Items, merchant => merchant.Name == "Active Shop");
    }

    [Fact]
    public async Task Get_merchants_by_id_returns_merchant()
    {
        Guid id = await _factory.SeedActiveMerchantAsync("Lookup Shop");
        HttpClient client = _factory.CreateClient();

        MerchantDto? merchant = await client.GetFromJsonAsync<MerchantDto>($"/api/merchants/{id}");

        Assert.NotNull(merchant);
        Assert.Equal("Lookup Shop", merchant.Name);
    }

    [Fact]
    public async Task Get_merchants_me_returns_owner_merchant()
    {
        Guid id = await _factory.SeedActiveMerchantAsync("My Shop", TestAuth.MerchantUser);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        MerchantDto? merchant = await client.GetFromJsonAsync<MerchantDto>("/api/merchants/me");

        Assert.NotNull(merchant);
        Assert.Equal(id, merchant.Id);
    }

    [Fact]
    public async Task Put_merchants_updates_owned_merchant()
    {
        Guid id = await _factory.SeedActiveMerchantAsync("Old Name");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PutAsJsonAsync(
            $"/api/merchants/{id}",
            SampleMerchant("New Name"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        MerchantDto? updated = await response.Content.ReadFromJsonAsync<MerchantDto>();
        Assert.Equal("New Name", updated?.Name);
    }

    [Fact]
    public async Task Put_merchants_returns_forbidden_for_non_owner()
    {
        Guid id = await _factory.SeedActiveMerchantAsync("Guarded Shop");
        HttpClient client = _factory.CreateClient(TestAuth.CustomerUser, Roles.Merchant);

        HttpResponseMessage response = await client.PutAsJsonAsync(
            $"/api/merchants/{id}",
            SampleMerchant("Hijacked"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Post_merchant_stores_creates_store()
    {
        Guid merchantId = await _factory.SeedActiveMerchantAsync("Store Owner");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/merchants/{merchantId}/stores",
            new StoreBody("Downtown", "12 Main St", 40.7, -74.0));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        StoreDto? store = await response.Content.ReadFromJsonAsync<StoreDto>();
        Assert.Equal(merchantId, store?.MerchantId);
    }

    [Fact]
    public async Task Get_merchant_stores_lists_stores()
    {
        Guid merchantId = await _factory.SeedActiveMerchantAsync("Listed Stores");
        await _factory.SeedStoreAsync(merchantId, "Branch One");
        HttpClient client = _factory.CreateClient();

        IReadOnlyList<StoreDto>? stores =
            await client.GetFromJsonAsync<IReadOnlyList<StoreDto>>($"/api/merchants/{merchantId}/stores");

        Assert.NotNull(stores);
        Assert.Contains(stores, store => store.Name == "Branch One");
    }

    [Fact]
    public async Task Get_stores_by_id_returns_store()
    {
        Guid merchantId = await _factory.SeedActiveMerchantAsync("Store Lookup");
        Guid storeId = await _factory.SeedStoreAsync(merchantId, "Findable");
        HttpClient client = _factory.CreateClient();

        StoreDto? store = await client.GetFromJsonAsync<StoreDto>($"/api/stores/{storeId}");

        Assert.NotNull(store);
        Assert.Equal("Findable", store.Name);
    }

    [Fact]
    public async Task Put_stores_updates_owned_store()
    {
        Guid merchantId = await _factory.SeedActiveMerchantAsync("Store Update");
        Guid storeId = await _factory.SeedStoreAsync(merchantId, "Before");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PutAsJsonAsync(
            $"/api/stores/{storeId}",
            new StoreBody("After", "99 New Rd", null, null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        StoreDto? store = await response.Content.ReadFromJsonAsync<StoreDto>();
        Assert.Equal("After", store?.Name);
    }

    [Fact]
    public async Task Patch_store_status_toggles_open_state()
    {
        Guid merchantId = await _factory.SeedActiveMerchantAsync("Store Status");
        Guid storeId = await _factory.SeedStoreAsync(merchantId, "Toggle");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsJsonAsync(
            $"/api/stores/{storeId}/status",
            new StatusBody(true));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        StoreDto? store = await response.Content.ReadFromJsonAsync<StoreDto>();
        Assert.True(store?.IsOpen);
    }

    [Fact]
    public async Task Patch_store_status_blocked_for_suspended_merchant()
    {
        Guid merchantId = await _factory.SeedActiveMerchantAsync("Suspended Shop");
        Guid storeId = await _factory.SeedStoreAsync(merchantId, "Locked Store");
        await _factory.SuspendMerchantAsync(merchantId);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsJsonAsync(
            $"/api/stores/{storeId}/status",
            new StatusBody(true));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_merchants_creates_pending_merchant_for_the_owner()
    {
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/merchants", SampleMerchant("Fresh Signup"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        MerchantDto? created = await response.Content.ReadFromJsonAsync<MerchantDto>();
        Assert.Equal(TestAuth.MerchantUser.ToString(), created?.OwnerId);
        Assert.Equal(1, (int)created!.Status);
    }

    [Fact]
    public async Task Post_merchants_allows_one_merchant_per_owner()
    {
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);
        await client.PostAsJsonAsync("/api/merchants", SampleMerchant("First Signup"));

        HttpResponseMessage second = await client.PostAsJsonAsync("/api/merchants", SampleMerchant("Second Signup"));

        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        ProblemDetails? problem = await second.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("merchant.already_exists", problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Get_merchants_me_returns_not_found_without_a_merchant()
    {
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.GetAsync("/api/merchants/me");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Get_merchants_me_returns_only_the_callers_own_merchant()
    {
        Guid mineId = await _factory.SeedActiveMerchantAsync("Mine", TestAuth.MerchantUser);
        Guid rivalId = await _factory.SeedActiveMerchantAsync("Rival", Guid.NewGuid());
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        MerchantDto? merchant = await client.GetFromJsonAsync<MerchantDto>("/api/merchants/me");

        Assert.NotNull(merchant);
        Assert.Equal(mineId, merchant.Id);
        Assert.NotEqual(rivalId, merchant.Id);
    }

    [Fact]
    public async Task Put_merchants_updates_all_profile_fields()
    {
        Guid id = await _factory.SeedActiveMerchantAsync("Before");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PutAsJsonAsync(
            $"/api/merchants/{id}",
            new MerchantBody("After", "Updated description", MerchantType.Grocery, "new@corner.test", "+15550002"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        MerchantDto? updated = await response.Content.ReadFromJsonAsync<MerchantDto>();
        Assert.Equal("After", updated?.Name);
        Assert.Equal("Updated description", updated?.Description);
        Assert.Equal(MerchantType.Grocery, updated?.MerchantType);
        Assert.Equal("new@corner.test", updated?.Email);
        Assert.Equal("+15550002", updated?.PhoneNumber);
    }

    [Fact]
    public async Task Patch_merchant_status_activates_a_pending_merchant()
    {
        Guid id = await _factory.SeedPendingMerchantAsync("Awaiting Review");
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage response = await client.PatchAsJsonAsync(
            $"/api/merchants/{id}/status",
            new MerchantStatusBody(2));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        MerchantDto? merchant = await response.Content.ReadFromJsonAsync<MerchantDto>();
        Assert.Equal(2, (int)merchant!.Status);
    }

    [Fact]
    public async Task Patch_merchant_status_suspends_an_active_merchant()
    {
        Guid id = await _factory.SeedActiveMerchantAsync("Active Shop");
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage response = await client.PatchAsJsonAsync(
            $"/api/merchants/{id}/status",
            new MerchantStatusBody(3));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        MerchantDto? merchant = await response.Content.ReadFromJsonAsync<MerchantDto>();
        Assert.Equal(3, (int)merchant!.Status);
    }

    [Fact]
    public async Task Patch_merchant_status_reactivates_a_suspended_merchant()
    {
        Guid id = await _factory.SeedActiveMerchantAsync("Comeback Shop");
        await _factory.SuspendMerchantAsync(id);
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage response = await client.PatchAsJsonAsync(
            $"/api/merchants/{id}/status",
            new MerchantStatusBody(2));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        MerchantDto? merchant = await response.Content.ReadFromJsonAsync<MerchantDto>();
        Assert.Equal(2, (int)merchant!.Status);
    }

    [Fact]
    public async Task Patch_merchant_status_cannot_send_a_merchant_back_to_pending()
    {
        Guid id = await _factory.SeedActiveMerchantAsync("Reset Attempt");
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage response = await client.PatchAsJsonAsync(
            $"/api/merchants/{id}/status",
            new MerchantStatusBody(1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_merchants_hides_pending_and_suspended_from_the_public()
    {
        Guid pendingId = await _factory.SeedPendingMerchantAsync("Pending Shop");
        Guid activeId = await _factory.SeedActiveMerchantAsync("Active Shop");
        Guid suspendedId = await _factory.SeedActiveMerchantAsync("Suspended Shop");
        await _factory.SuspendMerchantAsync(suspendedId);
        HttpClient client = _factory.CreateClient();

        PagedResult<MerchantDto>? page = await client.GetFromJsonAsync<PagedResult<MerchantDto>>("/api/merchants");

        Assert.NotNull(page);
        Assert.Contains(page.Items, merchant => merchant.Id == activeId);
        Assert.DoesNotContain(page.Items, merchant => merchant.Id == pendingId);
        Assert.DoesNotContain(page.Items, merchant => merchant.Id == suspendedId);
    }

    [Fact]
    public async Task Get_merchants_shows_every_status_to_admins()
    {
        Guid pendingId = await _factory.SeedPendingMerchantAsync("Pending Shop");
        Guid activeId = await _factory.SeedActiveMerchantAsync("Active Shop");
        Guid suspendedId = await _factory.SeedActiveMerchantAsync("Suspended Shop");
        await _factory.SuspendMerchantAsync(suspendedId);
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        PagedResult<MerchantDto>? page = await client.GetFromJsonAsync<PagedResult<MerchantDto>>("/api/merchants");

        Assert.NotNull(page);
        Assert.Contains(page.Items, merchant => merchant.Id == pendingId);
        Assert.Contains(page.Items, merchant => merchant.Id == activeId);
        Assert.Contains(page.Items, merchant => merchant.Id == suspendedId);
    }

    [Fact]
    public async Task Get_merchants_filters_by_status_for_admins()
    {
        await _factory.SeedPendingMerchantAsync("Pending Shop");
        Guid activeId = await _factory.SeedActiveMerchantAsync("Active Shop");
        Guid suspendedId = await _factory.SeedActiveMerchantAsync("Suspended Shop");
        await _factory.SuspendMerchantAsync(suspendedId);
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        PagedResult<MerchantDto>? page =
            await client.GetFromJsonAsync<PagedResult<MerchantDto>>("/api/merchants?status=3");

        Assert.NotNull(page);
        Assert.Contains(page.Items, merchant => merchant.Id == suspendedId);
        Assert.DoesNotContain(page.Items, merchant => merchant.Id == activeId);
    }

    [Fact]
    public async Task Post_merchant_stores_creates_store_under_the_merchant_starting_closed()
    {
        Guid merchantId = await _factory.SeedActiveMerchantAsync("Store Owner");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/merchants/{merchantId}/stores",
            new StoreBody("Downtown", "12 Main St", 40.7, -74.0));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        StoreDto? store = await response.Content.ReadFromJsonAsync<StoreDto>();
        Assert.Equal(merchantId, store?.MerchantId);
        Assert.False(store?.IsOpen);

        IReadOnlyList<StoreDto>? stores =
            await client.GetFromJsonAsync<IReadOnlyList<StoreDto>>($"/api/merchants/{merchantId}/stores");
        Assert.NotNull(stores);
        Assert.Contains(stores, created => created.Id == store!.Id);
    }

    [Fact]
    public async Task Post_merchant_stores_blocked_for_suspended_merchant()
    {
        Guid merchantId = await _factory.SeedActiveMerchantAsync("Suspended Owner");
        await _factory.SuspendMerchantAsync(merchantId);
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/merchants/{merchantId}/stores",
            new StoreBody("Blocked", "1 Nowhere St", null, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_store_status_opens_and_closes_the_store()
    {
        Guid merchantId = await _factory.SeedActiveMerchantAsync("Toggle Owner");
        Guid storeId = await _factory.SeedStoreAsync(merchantId, "Toggle");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage open = await client.PatchAsJsonAsync($"/api/stores/{storeId}/status", new StatusBody(true));
        HttpResponseMessage close = await client.PatchAsJsonAsync($"/api/stores/{storeId}/status", new StatusBody(false));

        Assert.Equal(HttpStatusCode.OK, open.StatusCode);
        StoreDto? opened = await open.Content.ReadFromJsonAsync<StoreDto>();
        Assert.True(opened?.IsOpen);
        Assert.Equal(HttpStatusCode.OK, close.StatusCode);
        StoreDto? closed = await close.Content.ReadFromJsonAsync<StoreDto>();
        Assert.False(closed?.IsOpen);
    }
}

public sealed class MerchantApiFactory : ApiFactory<Merchant.API.MerchantApiMarker, MerchantDbContext>
{
    private readonly TestClock _clock = new();

    internal async Task<Guid> SeedActiveMerchantAsync(string name, Guid? owner = null)
    {
        Guid id = Guid.Empty;

        await SeedAsync(context =>
        {
            var merchant = MerchantEntity.Create(
                (owner ?? TestAuth.MerchantUser).ToString(),
                name,
                "Seeded merchant",
                MerchantType.Restaurant,
                $"{Guid.NewGuid():N}@seed.test",
                "+15550000",
                _clock);

            merchant.Activate(_clock);
            id = merchant.Id;
            context.Merchants.Add(merchant);

            return Task.CompletedTask;
        });

        return id;
    }

    internal async Task<Guid> SeedPendingMerchantAsync(string name, Guid? owner = null)
    {
        Guid id = Guid.Empty;

        await SeedAsync(context =>
        {
            var merchant = MerchantEntity.Create(
                (owner ?? TestAuth.MerchantUser).ToString(),
                name,
                "Seeded merchant",
                MerchantType.Restaurant,
                $"{Guid.NewGuid():N}@seed.test",
                "+15550000",
                _clock);

            id = merchant.Id;
            context.Merchants.Add(merchant);

            return Task.CompletedTask;
        });

        return id;
    }

    internal async Task<Guid> SeedStoreAsync(Guid merchantId, string name)
    {
        Guid id = Guid.Empty;

        await SeedAsync(context =>
        {
            MerchantEntity merchant = context.Merchants.First(m => m.Id == merchantId);
            var store = StoreEntity.Create(
                merchant, name, "1 Seeded St", null, null, null, null, _clock);

            id = store.Id;
            context.Stores.Add(store);

            return Task.CompletedTask;
        });

        return id;
    }

    internal async Task SuspendMerchantAsync(Guid merchantId) => await SeedAsync(context =>
    {
        MerchantEntity merchant = context.Merchants.First(m => m.Id == merchantId);
        merchant.Suspend(_clock);

        return Task.CompletedTask;
    });
}
