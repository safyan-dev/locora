using Locora.Catalog.Application.Abstractions;
using Locora.Catalog.Application.Features.Products.Dtos;
using Locora.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Locora.Catalog.Infrastructure.Persistence.Repositories;

internal sealed class ProductRepository(CatalogDbContext dbContext) : IProductRepository
{
    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Products.FirstOrDefaultAsync(product => product.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<ProductDto> Items, int TotalCount)> SearchAsync(
        Guid? storeId,
        Guid? categoryId,
        bool? isAvailable,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Product> query = dbContext.Products.AsNoTracking();

        if (storeId.HasValue && storeId.Value != Guid.Empty)
        {
            query = query.Where(product => product.StoreId == storeId.Value);
        }

        if (categoryId.HasValue && categoryId.Value != Guid.Empty)
        {
            query = query.Where(product => product.CategoryId == categoryId.Value);
        }

        if (isAvailable.HasValue)
        {
            query = query.Where(product => product.IsAvailable == isAvailable.Value);
        }

        string? term = search?.Trim();

        if (!string.IsNullOrWhiteSpace(term))
        {
            // Case-insensitive matching: Npgsql translates the ordinal comparison to
            // ILIKE, and the in-memory provider used by the tests evaluates it directly.
            query = query.Where(product => product.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        int total = await query.CountAsync(cancellationToken);

        List<Product> items = await query
            .OrderBy(product => product.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items.Select(ProductDto.FromDomain).ToList(), total);
    }

    public void Add(Product product) => dbContext.Products.Add(product);

    public void Remove(Product product) => dbContext.Products.Remove(product);
}
