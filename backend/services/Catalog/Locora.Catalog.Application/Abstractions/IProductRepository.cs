using Locora.Catalog.Application.Features.Products.Dtos;
using Locora.Catalog.Domain.Entities;

namespace Locora.Catalog.Application.Abstractions;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<ProductDto> Items, int TotalCount)> SearchAsync(
        Guid? storeId,
        Guid? categoryId,
        bool? isAvailable,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    void Add(Product product);

    void Remove(Product product);
}
