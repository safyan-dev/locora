using Locora.Merchant.Application.Abstractions;
using Locora.Merchant.Application.Features.Merchants.Dtos;
using Locora.Merchant.Domain.Enums;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Results;

namespace Locora.Merchant.Application.Features.Merchants.Queries.GetMerchants;

public sealed record GetMerchantsQuery(MerchantStatus? Status, int Page = 1, int PageSize = 20)
    : IQuery<PagedResult<MerchantDto>>;

/// <summary>
/// The storefront lists Active merchants only. Admins manage the lifecycle, so they may ask
/// for any status — or none, to see every merchant including Pending ones awaiting review.
/// </summary>
public sealed class GetMerchantsQueryHandler(IMerchantRepository merchants, ICurrentUser currentUser)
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

        MerchantStatus? status = query.Status;

        if (!currentUser.IsInRole("admin"))
        {
            status = MerchantStatus.Active;
        }

        (IReadOnlyList<MerchantDto> items, int total) =
            await merchants.ListAsync(page, pageSize, status, cancellationToken);

        return new PagedResult<MerchantDto>(items, page, pageSize, total);
    }
}
