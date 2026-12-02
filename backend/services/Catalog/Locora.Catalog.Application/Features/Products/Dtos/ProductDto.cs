using Locora.Catalog.Domain.Entities;

namespace Locora.Catalog.Application.Features.Products.Dtos;

public sealed record ProductDto(
    Guid Id,
    Guid StoreId,
    Guid CategoryId,
    string Name,
    string Description,
    decimal Price,
    string? ImageUrl,
    bool IsAvailable,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static ProductDto FromDomain(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        return new ProductDto(
            product.Id,
            product.StoreId,
            product.CategoryId,
            product.Name,
            product.Description,
            product.Price,
            product.ImageUrl,
            product.IsAvailable,
            product.CreatedAt,
            product.UpdatedAt);
    }
}
