using System.Net;
using System.Net.Http.Json;
using Locora.Catalog.Application.Features.Categories.Dtos;
using Locora.Catalog.Application.Features.Products.Dtos;
using Locora.Catalog.Infrastructure;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Hosting;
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
}

public sealed class CatalogApiFactory : ApiFactory<Catalog.API.CatalogApiMarker, CatalogDbContext>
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

    internal async Task<Guid> SeedProductAsync(Guid storeId, Guid categoryId, string name)
    {
        Guid id = Guid.Empty;

        await SeedAsync(context =>
        {
            var product = ProductEntity.Create(
                storeId, categoryId, name, "Seeded product", 9.99m, null, _clock);

            id = product.Id;
            context.Products.Add(product);

            return Task.CompletedTask;
        });

        return id;
    }
}
