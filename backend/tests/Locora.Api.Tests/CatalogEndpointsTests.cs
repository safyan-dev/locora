using System.Net;
using System.Net.Http.Json;
using Locora.Catalog.Application.Features.Categories.Dtos;
using Locora.Catalog.Application.Features.Products.Dtos;
using Locora.Catalog.Infrastructure;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Xunit;
using CategoryEntity = Locora.Catalog.Domain.Entities.Category;
using ProductEntity = Locora.Catalog.Domain.Entities.Product;

namespace Locora.Api.Tests;

public sealed class CatalogEndpointsTests : IDisposable
{
    private readonly CatalogApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private sealed record CategoryBody(string Name, string? Description);

    private sealed record ProductBody(Guid CategoryId, string Name, string Description, decimal Price, string? ImageUrl);

    private sealed record UpdateProductBody(string Name, string Description, decimal Price, string? ImageUrl);

    private sealed record AvailabilityBody(bool IsAvailable);

    [Fact]
    public async Task Post_store_categories_creates_category()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/stores/{storeId}/categories",
            new CategoryBody("Mains", "Main dishes"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CategoryDto? category = await response.Content.ReadFromJsonAsync<CategoryDto>();
        Assert.Equal("Mains", category?.Name);
    }

    [Fact]
    public async Task Get_store_categories_lists_categories()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Drinks");
        HttpClient client = _factory.CreateClient();

        List<CategoryDto>? categories =
            await client.GetFromJsonAsync<List<CategoryDto>>($"/api/stores/{storeId}/categories");

        Assert.NotNull(categories);
        Assert.Contains(categories, category => category.Id == categoryId);
    }

    [Fact]
    public async Task Put_categories_updates_category()
    {
        Guid categoryId = await _factory.SeedCategoryAsync(CatalogApiFactory.OwnedStoreId, "Before");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PutAsJsonAsync(
            $"/api/categories/{categoryId}",
            new CategoryBody("After", "Updated"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CategoryDto? category = await response.Content.ReadFromJsonAsync<CategoryDto>();
        Assert.Equal("After", category?.Name);
    }

    [Fact]
    public async Task Delete_categories_removes_empty_category()
    {
        Guid categoryId = await _factory.SeedCategoryAsync(CatalogApiFactory.OwnedStoreId, "Empty");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.DeleteAsync($"/api/categories/{categoryId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Post_store_products_creates_product()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/stores/{storeId}/products",
            new ProductBody(categoryId, "Margherita", "Tomato and basil", 12.50m, null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        ProductDto? product = await response.Content.ReadFromJsonAsync<ProductDto>();
        Assert.Equal(12.50m, product?.Price);
    }

    [Fact]
    public async Task Get_store_products_lists_products()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid productId = await _factory.SeedProductAsync(storeId, categoryId, "Listed");
        HttpClient client = _factory.CreateClient();

        PagedResult<ProductDto>? page =
            await client.GetFromJsonAsync<PagedResult<ProductDto>>($"/api/stores/{storeId}/products");

        Assert.NotNull(page);
        Assert.Contains(page.Items, product => product.Id == productId);
    }

    [Fact]
    public async Task Get_products_by_id_returns_product()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid productId = await _factory.SeedProductAsync(storeId, categoryId, "Single");
        HttpClient client = _factory.CreateClient();

        ProductDto? product = await client.GetFromJsonAsync<ProductDto>($"/api/products/{productId}");

        Assert.NotNull(product);
        Assert.Equal("Single", product.Name);
    }

    [Fact]
    public async Task Put_products_updates_product()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid productId = await _factory.SeedProductAsync(storeId, categoryId, "Old");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PutAsJsonAsync(
            $"/api/products/{productId}",
            new UpdateProductBody("New", "Updated", 15.00m, null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        ProductDto? product = await response.Content.ReadFromJsonAsync<ProductDto>();
        Assert.Equal(15.00m, product?.Price);
    }

    [Fact]
    public async Task Patch_product_availability_toggles_state()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid productId = await _factory.SeedProductAsync(storeId, categoryId, "Toggle");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PatchAsJsonAsync(
            $"/api/products/{productId}/availability",
            new AvailabilityBody(false));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        ProductDto? product = await response.Content.ReadFromJsonAsync<ProductDto>();
        Assert.False(product?.IsAvailable);
    }

    [Fact]
    public async Task Delete_products_removes_product()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid productId = await _factory.SeedProductAsync(storeId, categoryId, "Removable");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.DeleteAsync($"/api/products/{productId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Post_store_products_blocked_for_suspended_merchant()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        await _factory.SuspendStoreMerchantAsync(storeId);
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/stores/{storeId}/products",
            new ProductBody(categoryId, "Blocked", "Suspended merchant", 5.00m, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_products_search_filters_by_availability()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid available = await _factory.SeedProductAsync(storeId, categoryId, "Available");
        Guid hidden = await _factory.SeedProductAsync(storeId, categoryId, "Hidden");
        await _factory.HideProductAsync(hidden);
        HttpClient client = _factory.CreateClient();

        // Free-text search relies on PostgreSQL ILIKE, so this asserts the
        // provider-independent availability filter instead.
        PagedResult<ProductDto>? page =
            await client.GetFromJsonAsync<PagedResult<ProductDto>>(
                $"/api/products/search?storeId={storeId}&isAvailable=true");

        Assert.NotNull(page);
        Assert.Contains(page.Items, product => product.Id == available);
        Assert.DoesNotContain(page.Items, product => product.Id == hidden);
    }

    [Fact]
    public async Task Get_store_categories_only_lists_that_stores_categories()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid ownCategory = await _factory.SeedCategoryAsync(storeId, "Shared Name");
        var rivalStore = Guid.NewGuid();
        Guid rivalCategory = await _factory.SeedCategoryAsync(rivalStore, "Shared Name");
        HttpClient client = _factory.CreateClient();

        List<CategoryDto>? own = await client.GetFromJsonAsync<List<CategoryDto>>($"/api/stores/{storeId}/categories");
        List<CategoryDto>? rival = await client.GetFromJsonAsync<List<CategoryDto>>($"/api/stores/{rivalStore}/categories");

        Assert.NotNull(own);
        Assert.Contains(own, category => category.Id == ownCategory);
        Assert.DoesNotContain(own, category => category.Id == rivalCategory);
        Assert.NotNull(rival);
        Assert.Contains(rival, category => category.Id == rivalCategory);
        Assert.DoesNotContain(rival, category => category.Id == ownCategory);
    }

    [Fact]
    public async Task Delete_categories_blocked_while_products_remain()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Non Empty");
        Guid productId = await _factory.SeedProductAsync(storeId, categoryId, "Last Item");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage blocked = await client.DeleteAsync($"/api/categories/{categoryId}");

        Assert.Equal(HttpStatusCode.BadRequest, blocked.StatusCode);
        ProblemDetails? problem = await blocked.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("category.not_empty", problem?.Extensions["code"]?.ToString());

        HttpResponseMessage removeProduct = await client.DeleteAsync($"/api/products/{productId}");
        HttpResponseMessage removeCategory = await client.DeleteAsync($"/api/categories/{categoryId}");

        Assert.Equal(HttpStatusCode.NoContent, removeProduct.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, removeCategory.StatusCode);
    }

    [Fact]
    public async Task Post_store_products_binds_product_to_store_and_category()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/stores/{storeId}/products",
            new ProductBody(categoryId, "Margherita", "Tomato and basil", 12.50m, null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        ProductDto? created = await response.Content.ReadFromJsonAsync<ProductDto>();
        Assert.Equal(storeId, created?.StoreId);
        Assert.Equal(categoryId, created?.CategoryId);
        Assert.True(created?.IsAvailable);

        ProductDto? fetched = await client.GetFromJsonAsync<ProductDto>($"/api/products/{created!.Id}");
        Assert.Equal(storeId, fetched?.StoreId);
        Assert.Equal(categoryId, fetched?.CategoryId);
    }

    [Fact]
    public async Task Post_store_products_rejects_categories_from_another_store()
    {
        var rivalStore = Guid.NewGuid();
        Guid rivalCategory = await _factory.SeedCategoryAsync(rivalStore, "Rival Menus");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/stores/{CatalogApiFactory.OwnedStoreId}/products",
            new ProductBody(rivalCategory, "Smuggled", "Category from another store", 5.00m, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("product.category_mismatch", problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Post_store_products_rejects_non_positive_prices()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/stores/{storeId}/products",
            new ProductBody(categoryId, "Free Lunch", "Price must be positive", 0m, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Put_products_updates_price_and_persists_it()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid productId = await _factory.SeedProductAsync(storeId, categoryId, "Priced");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PutAsJsonAsync(
            $"/api/products/{productId}",
            new UpdateProductBody("Repriced", "Updated", 19.50m, null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        ProductDto? updated = await response.Content.ReadFromJsonAsync<ProductDto>();
        Assert.Equal(19.50m, updated?.Price);

        ProductDto? fetched = await client.GetFromJsonAsync<ProductDto>($"/api/products/{productId}");
        Assert.Equal(19.50m, fetched?.Price);
    }

    [Fact]
    public async Task Patch_product_availability_round_trips_and_is_represented()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid productId = await _factory.SeedProductAsync(storeId, categoryId, "Seasonal");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage hide = await client.PatchAsJsonAsync(
            $"/api/products/{productId}/availability", new AvailabilityBody(false));

        Assert.Equal(HttpStatusCode.OK, hide.StatusCode);
        ProductDto? hidden = await hide.Content.ReadFromJsonAsync<ProductDto>();
        Assert.False(hidden?.IsAvailable);
        Assert.False((await client.GetFromJsonAsync<ProductDto>($"/api/products/{productId}"))?.IsAvailable);

        HttpResponseMessage restore = await client.PatchAsJsonAsync(
            $"/api/products/{productId}/availability", new AvailabilityBody(true));

        Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
        ProductDto? restored = await restore.Content.ReadFromJsonAsync<ProductDto>();
        Assert.True(restored?.IsAvailable);
        Assert.True((await client.GetFromJsonAsync<ProductDto>($"/api/products/{productId}"))?.IsAvailable);
    }

    [Fact]
    public async Task Get_store_products_represents_availability_flags()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid available = await _factory.SeedProductAsync(storeId, categoryId, "Available");
        Guid hidden = await _factory.SeedProductAsync(storeId, categoryId, "Hidden");
        await _factory.HideProductAsync(hidden);
        HttpClient client = _factory.CreateClient();

        PagedResult<ProductDto>? page =
            await client.GetFromJsonAsync<PagedResult<ProductDto>>($"/api/stores/{storeId}/products");

        Assert.NotNull(page);
        Assert.Contains(page.Items, product => product.Id == available && product.IsAvailable);
        Assert.Contains(page.Items, product => product.Id == hidden && !product.IsAvailable);
    }

    [Fact]
    public async Task Get_store_products_filters_by_availability()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid available = await _factory.SeedProductAsync(storeId, categoryId, "Available");
        Guid hidden = await _factory.SeedProductAsync(storeId, categoryId, "Hidden");
        await _factory.HideProductAsync(hidden);
        HttpClient client = _factory.CreateClient();

        PagedResult<ProductDto>? unavailableOnly =
            await client.GetFromJsonAsync<PagedResult<ProductDto>>($"/api/stores/{storeId}/products?isAvailable=false");

        Assert.NotNull(unavailableOnly);
        Assert.Contains(unavailableOnly.Items, product => product.Id == hidden);
        Assert.DoesNotContain(unavailableOnly.Items, product => product.Id == available);

        PagedResult<ProductDto>? availableOnly =
            await client.GetFromJsonAsync<PagedResult<ProductDto>>($"/api/stores/{storeId}/products?isAvailable=true");

        Assert.NotNull(availableOnly);
        Assert.Contains(availableOnly.Items, product => product.Id == available);
        Assert.DoesNotContain(availableOnly.Items, product => product.Id == hidden);
    }

    [Fact]
    public async Task Get_products_search_scopes_by_store_and_category()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid firstCategory = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid secondCategory = await _factory.SeedCategoryAsync(storeId, "Drinks");
        Guid storeProduct = await _factory.SeedProductAsync(storeId, firstCategory, "Store Item");
        Guid drinkProduct = await _factory.SeedProductAsync(storeId, secondCategory, "Store Drink");
        var rivalStore = Guid.NewGuid();
        Guid rivalCategory = await _factory.SeedCategoryAsync(rivalStore, "Rival Menus");
        Guid rivalProduct = await _factory.SeedProductAsync(rivalStore, rivalCategory, "Rival Item");
        HttpClient client = _factory.CreateClient();

        PagedResult<ProductDto>? everything =
            await client.GetFromJsonAsync<PagedResult<ProductDto>>("/api/products/search");
        Assert.NotNull(everything);
        Assert.Contains(everything.Items, product => product.Id == rivalProduct);

        PagedResult<ProductDto>? storeScoped =
            await client.GetFromJsonAsync<PagedResult<ProductDto>>($"/api/products/search?storeId={storeId}");
        Assert.NotNull(storeScoped);
        Assert.Contains(storeScoped.Items, product => product.Id == storeProduct);
        Assert.DoesNotContain(storeScoped.Items, product => product.Id == rivalProduct);

        PagedResult<ProductDto>? categoryScoped = await client.GetFromJsonAsync<PagedResult<ProductDto>>(
            $"/api/products/search?storeId={storeId}&categoryId={secondCategory}");
        Assert.NotNull(categoryScoped);
        Assert.Contains(categoryScoped.Items, product => product.Id == drinkProduct);
        Assert.DoesNotContain(categoryScoped.Items, product => product.Id == storeProduct);
    }

    [Fact]
    public async Task Get_products_search_matches_names_case_insensitively()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid margherita = await _factory.SeedProductAsync(storeId, categoryId, "Margherita");
        await _factory.SeedProductAsync(storeId, categoryId, "Diavola");
        HttpClient client = _factory.CreateClient();

        // Free-text search is provider-agnostic, so it is verified on the in-memory database.
        PagedResult<ProductDto>? lowerCase = await client.GetFromJsonAsync<PagedResult<ProductDto>>(
            $"/api/products/search?storeId={storeId}&search=marg");

        Assert.NotNull(lowerCase);
        Assert.Contains(lowerCase.Items, product => product.Id == margherita);
        Assert.DoesNotContain(lowerCase.Items, product => product.Name == "Diavola");

        PagedResult<ProductDto>? upperCase = await client.GetFromJsonAsync<PagedResult<ProductDto>>(
            $"/api/products/search?storeId={storeId}&search=DIAV");

        Assert.NotNull(upperCase);
        Assert.Contains(upperCase.Items, product => product.Name == "Diavola");
        Assert.DoesNotContain(upperCase.Items, product => product.Id == margherita);
    }

    [Fact]
    public async Task Get_products_search_filters_price_and_sorts()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid cheap = await _factory.SeedProductAsync(storeId, categoryId, "Budget Bean", 2.50m);
        Guid mid = await _factory.SeedProductAsync(storeId, categoryId, "Standard Loaf", 5.00m);
        await _factory.SeedProductAsync(storeId, categoryId, "Premium Ham", 20.00m);
        HttpClient client = _factory.CreateClient();

        PagedResult<ProductDto>? priceBand = await client.GetFromJsonAsync<PagedResult<ProductDto>>(
            $"/api/products/search?storeId={storeId}&minPrice=2&maxPrice=10&sort=price-asc");

        Assert.NotNull(priceBand);
        Assert.Equal([cheap, mid], priceBand.Items.Select(product => product.Id));

        PagedResult<ProductDto>? dearestFirst = await client.GetFromJsonAsync<PagedResult<ProductDto>>(
            $"/api/products/search?storeId={storeId}&sort=price-desc");

        Assert.NotNull(dearestFirst);
        Assert.Equal("Premium Ham", dearestFirst.Items[0].Name);
    }

    [Fact]
    public async Task Get_store_products_filters_price_and_sorts()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid cheap = await _factory.SeedProductAsync(storeId, categoryId, "Budget Bean", 2.50m);
        Guid mid = await _factory.SeedProductAsync(storeId, categoryId, "Standard Loaf", 5.00m);
        await _factory.SeedProductAsync(storeId, categoryId, "Premium Ham", 20.00m);
        HttpClient client = _factory.CreateClient();

        PagedResult<ProductDto>? dearestUnderTen = await client.GetFromJsonAsync<PagedResult<ProductDto>>(
            $"/api/stores/{storeId}/products?maxPrice=10&sort=price-desc");

        Assert.NotNull(dearestUnderTen);
        Assert.Equal([mid, cheap], dearestUnderTen.Items.Select(product => product.Id));
    }

    [Fact]
    public async Task Delete_products_removes_product_from_catalog()
    {
        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await _factory.SeedCategoryAsync(storeId, "Food");
        Guid productId = await _factory.SeedProductAsync(storeId, categoryId, "Retired");
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.DeleteAsync($"/api/products/{productId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        HttpResponseMessage fetched = await client.GetAsync($"/api/products/{productId}");
        Assert.Equal(HttpStatusCode.NotFound, fetched.StatusCode);

        PagedResult<ProductDto>? page =
            await client.GetFromJsonAsync<PagedResult<ProductDto>>($"/api/stores/{storeId}/products");
        Assert.NotNull(page);
        Assert.DoesNotContain(page.Items, product => product.Id == productId);
    }
}

public class CatalogApiFactory : ApiFactory<Catalog.API.CatalogApiMarker, CatalogDbContext>
{
    internal static readonly Guid OwnedStoreId = Guid.Parse("a0000000-0000-0000-0000-000000000001");

    private readonly TestClock _clock = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        // Store ownership lives in the Merchant service; configure it for the test host.
        builder.UseSetting($"Catalog:StoreOwners:{OwnedStoreId}", TestAuth.MerchantUser.ToString());
    }

    internal async Task<Guid> SeedCategoryAsync(Guid storeId, string name)
    {
        Guid id = Guid.Empty;

        await SeedAsync(context =>
        {
            var category = CategoryEntity.Create(storeId, name, null, _clock);
            id = category.Id;
            context.Categories.Add(category);

            return Task.CompletedTask;
        });

        return id;
    }

    internal async Task HideProductAsync(Guid productId) => await SeedAsync(context =>
                                                                 {
                                                                     ProductEntity product = context.Products.First(product => product.Id == productId);
                                                                     product.ChangeAvailability(false, _clock);

                                                                     return Task.CompletedTask;
                                                                 });

    internal async Task<Guid> SeedProductAsync(Guid storeId, Guid categoryId, string name, decimal price = 9.99m)
    {
        Guid id = Guid.Empty;

        await SeedAsync(context =>
        {
            var product = ProductEntity.Create(
                storeId, categoryId, name, "Seeded product", price, null, _clock);

            id = product.Id;
            context.Products.Add(product);

            return Task.CompletedTask;
        });

        return id;
    }

    /** Projects the owning merchant as suspended, as the merchant status consumer would. */
    internal async Task SuspendStoreMerchantAsync(Guid storeId) => await SeedAsync(context =>
    {
        var ownedStore = new Catalog.Domain.Entities.OwnedStore(
            storeId, TestAuth.MerchantUser.ToString());
        ownedStore.UpdateMerchantStatus(Catalog.Domain.Entities.OwnedMerchantStatus.Suspended);
        context.Set<Catalog.Domain.Entities.OwnedStore>().Add(ownedStore);

        return Task.CompletedTask;
    });
}
