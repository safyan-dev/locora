using Locora.Order.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Locora.Order.Application.Products;

/// <summary>
/// Development implementation of <see cref="IProductCatalog"/>.
/// </summary>
/// <remarks>
/// Products are declared in configuration under
/// <c>Order:Products:{productId}</c> with <c>Name</c>, <c>Price</c>, <c>StoreId</c> and
/// <c>IsAvailable</c>. This keeps catalog data out of the Order database while making the
/// checkout path fully exercisable before service-to-service integration exists.
/// </remarks>
public sealed class ConfiguredProductCatalog(IConfiguration configuration) : IProductCatalog
{
    public Task<ProductSnapshot?> GetAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        IConfigurationSection section = configuration.GetSection($"Order:Products:{productId}");

        if (!section.Exists())
        {
            return Task.FromResult<ProductSnapshot?>(null);
        }

        string? name = section["Name"];
        string? price = section["Price"];
        string? storeId = section["StoreId"];

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(price) || string.IsNullOrWhiteSpace(storeId))
        {
            return Task.FromResult<ProductSnapshot?>(null);
        }

        bool isAvailable = !bool.TryParse(section["IsAvailable"], out bool available) || available;

        return Task.FromResult<ProductSnapshot?>(
            new ProductSnapshot(
                productId,
                Guid.Parse(storeId),
                name,
                decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture),
                isAvailable));
    }
}
