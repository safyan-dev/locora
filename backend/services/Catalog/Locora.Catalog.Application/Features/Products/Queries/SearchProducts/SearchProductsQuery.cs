using Locora.Catalog.Application.Abstractions;
using Locora.Catalog.Application.Features.Products.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;

namespace Locora.Catalog.Application.Features.Products.Queries.SearchProducts;

public sealed record SearchProductsQuery(
    Guid? StoreId,
    Guid? CategoryId,
    bool? IsAvailable,
    string? Search,
    decimal? MinPrice,
    decimal? MaxPrice,
    string? Sort,
    int Page = 1,
    int PageSize = 20) : IQuery<PagedResult<ProductDto>>;

public sealed class SearchProductsQueryHandler(IProductRepository products)
    : IQueryHandler<SearchProductsQuery, PagedResult<ProductDto>>
{
    private const int MaxPageSize = 100;

    public async Task<Result<PagedResult<ProductDto>>> HandleAsync(
        SearchProductsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        int page = Math.Max(1, query.Page);
        int pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        ProductFilter filter = new(
            query.StoreId,
            query.CategoryId,
            query.IsAvailable,
            query.Search,
            query.MinPrice,
            query.MaxPrice,
            query.Sort);

        (IReadOnlyList<ProductDto> items, int total) = await products.SearchAsync(
            filter,
            page,
            pageSize,
            cancellationToken);

        return new PagedResult<ProductDto>(items, page, pageSize, total);
    }
}
