using Locora.Merchant.Application.Abstractions;
using Locora.Merchant.Application.Features.Merchants.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;

namespace Locora.Merchant.Application.Features.Merchants.Queries.GetMerchants;

public sealed record GetMerchantsQuery(int Page = 1, int PageSize = 20) : IQuery<PagedResult<MerchantDto>>;

public sealed class GetMerchantsQueryHandler(IMerchantRepository merchants)
    : IQueryHandler<GetMerchantsQuery, PagedResult<MerchantDto>>
{
    private const int MaxPageSize = 100;

    public async Task<Result<PagedResult<MerchantDto>>> HandleAsync(
        GetMerchantsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        int page = Math.Max(1, query.Page);
        int pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        (IReadOnlyList<MerchantDto> items, int total) =
            await merchants.GetActiveAsync(page, pageSize, cancellationToken);

        return new PagedResult<MerchantDto>(items, page, pageSize, total);
    }
}
