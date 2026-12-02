using System.Net;
using System.Net.Http.Json;
using Locora.Merchant.Application.Features.Merchants.Dtos;
using Locora.Merchant.Application.Features.Stores.Dtos;
using Locora.Merchant.Domain.Enums;
using Locora.Merchant.Infrastructure;
using Locora.SharedKernel.Results;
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
}
