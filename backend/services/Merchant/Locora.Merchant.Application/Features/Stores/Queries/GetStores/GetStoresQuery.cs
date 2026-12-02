using Locora.Merchant.Application.Abstractions;
using Locora.Merchant.Application.Features.Stores.Dtos;
using Locora.Merchant.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;

namespace Locora.Merchant.Application.Features.Stores.Queries.GetStores;

public sealed record GetStoresQuery(int Page = 1, int PageSize = 20) : IQuery<PagedResult<StoreDto>>;

public sealed class GetStoresQueryHandler(IStoreRepository stores)
    : IQueryHandler<GetStoresQuery, PagedResult<StoreDto>>
{
    private const int MaxPageSize = 100;

    public async Task<Result<PagedResult<StoreDto>>> HandleAsync(
        GetStoresQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        int page = Math.Max(1, query.Page);
        int pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        (IReadOnlyList<Store> items, int total) =
            await stores.GetPagedAsync(page, pageSize, cancellationToken);

        return new PagedResult<StoreDto>(
            [.. items.Select(StoreDto.FromDomain)],
            page,
            pageSize,
            total);
    }
}
