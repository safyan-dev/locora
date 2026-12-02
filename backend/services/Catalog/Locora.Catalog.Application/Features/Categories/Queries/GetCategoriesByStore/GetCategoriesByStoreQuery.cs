using Locora.Catalog.Application.Abstractions;
using Locora.Catalog.Application.Features.Categories.Dtos;
using Locora.Catalog.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;

namespace Locora.Catalog.Application.Features.Categories.Queries.GetCategoriesByStore;

public sealed record GetCategoriesByStoreQuery(Guid StoreId) : IQuery<IReadOnlyList<CategoryDto>>;

public sealed class GetCategoriesByStoreQueryHandler(ICategoryRepository categories)
    : IQueryHandler<GetCategoriesByStoreQuery, IReadOnlyList<CategoryDto>>
{
    public async Task<Result<IReadOnlyList<CategoryDto>>> HandleAsync(
        GetCategoriesByStoreQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        IReadOnlyList<Category> items = await categories.GetByStoreIdAsync(query.StoreId, cancellationToken);
        IReadOnlyList<CategoryDto> dtos = [.. items.Select(CategoryDto.FromDomain)];

        return Result.Success(dtos);
    }
}
