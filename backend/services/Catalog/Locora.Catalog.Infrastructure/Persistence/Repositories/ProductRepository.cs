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
        ProductFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Product> query = dbContext.Products.AsNoTracking();

        if (filter.StoreId.HasValue && filter.StoreId.Value != Guid.Empty)
        {
            query = query.Where(product => product.StoreId == filter.StoreId.Value);
        }

        if (filter.CategoryId.HasValue && filter.CategoryId.Value != Guid.Empty)
        {
            query = query.Where(product => product.CategoryId == filter.CategoryId.Value);
        }

        if (filter.IsAvailable.HasValue)
        {
            query = query.Where(product => product.IsAvailable == filter.IsAvailable.Value);
        }

        if (filter.MinPrice.HasValue)
        {
            query = query.Where(product => product.Price >= filter.MinPrice.Value);
        }

        if (filter.MaxPrice.HasValue)
        {
            query = query.Where(product => product.Price <= filter.MaxPrice.Value);
        }

        string? term = filter.Search?.Trim();

        if (!string.IsNullOrWhiteSpace(term))
        {
            // Case-insensitive match. PostgreSQL translates ILIKE; the in-memory provider the
            // endpoint tests run on cannot translate it and evaluates the StringComparison
            // overload instead. Npgsql has no translation for either overloads or lowering.
            query = dbContext.Database.IsNpgsql()
                ? query.Where(product => EF.Functions.ILike(product.Name, $"%{term}%"))
                : query.Where(product =>
                    product.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        // Recognised sorts only; anything else keeps the catalogue's name ordering.
        query = filter.Sort switch
        {
            "price-asc" => query.OrderBy(product => product.Price),
            "price-desc" => query.OrderByDescending(product => product.Price),
            _ => query.OrderBy(product => product.Name),
        };

        int total = await query.CountAsync(cancellationToken);

        List<Product> items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items.Select(ProductDto.FromDomain).ToList(), total);
    }

    public void Add(Product product) => dbContext.Products.Add(product);

    public void Remove(Product product) => dbContext.Products.Remove(product);
}
