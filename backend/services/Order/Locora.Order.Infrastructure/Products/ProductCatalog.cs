using Locora.Order.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Locora.Order.Infrastructure.Products;

/// <summary>
/// Answers product lookups from the local projection fed by catalog service events.
/// Configuration remains a fallback for products created before the projection existed.
/// </summary>
public sealed class ProductCatalog(OrderDbContext dbContext, IConfiguration configuration) : IProductCatalog
{
    public async Task<ProductSnapshot?> GetAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        Domain.Entities.CatalogProduct? product = await dbContext.Set<Domain.Entities.CatalogProduct>()
            .FirstOrDefaultAsync(row => row.ProductId == productId, cancellationToken);

        if (product is not null)
        {
            if (string.IsNullOrEmpty(product.Name))
            {
                // Availability event arrived first; the name/price are still unknown.
                return null;
            }

            return new ProductSnapshot(
                product.ProductId,
                product.StoreId,
                product.Name,
                product.Price,
                product.IsAvailable);
        }

        IConfigurationSection section = configuration.GetSection($"Order:Products:{productId}");

        if (!section.Exists())
        {
            return null;
        }

        string? name = section["Name"];
        string? price = section["Price"];
        string? storeId = section["StoreId"];

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(price) || string.IsNullOrWhiteSpace(storeId))
        {
            return null;
        }

        bool isAvailable = !bool.TryParse(section["IsAvailable"], out bool available) || available;

        return new ProductSnapshot(
            productId,
            Guid.Parse(storeId),
            name,
            decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture),
            isAvailable);
    }
}
