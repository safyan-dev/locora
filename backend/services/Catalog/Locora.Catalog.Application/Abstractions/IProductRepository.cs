using Locora.Catalog.Application.Features.Products.Dtos;
using Locora.Catalog.Domain.Entities;

namespace Locora.Catalog.Application.Abstractions;

/// <summary>The constraints a product search supports. Nulls mean "no constraint".</summary>
public sealed record ProductFilter(
    Guid? StoreId,
    Guid? CategoryId,
    bool? IsAvailable,
    string? Search,
    decimal? MinPrice,
    decimal? MaxPrice,
    string? Sort);

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<ProductDto> Items, int TotalCount)> SearchAsync(
        ProductFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    void Add(Product product);

    void Remove(Product product);
}
