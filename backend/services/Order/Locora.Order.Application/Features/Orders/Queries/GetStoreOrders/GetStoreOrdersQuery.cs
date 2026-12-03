using Locora.Order.Application.Abstractions;
using Locora.Order.Application.Features.Orders.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;

namespace Locora.Order.Application.Features.Orders.Queries.GetStoreOrders;

public sealed record GetStoreOrdersQuery(Guid StoreId, int Page = 1, int PageSize = 20)
    : IQuery<PagedResult<OrderSummaryDto>>;

public sealed class GetStoreOrdersQueryHandler(
    IOrderRepository orders,
    IStoreOwnershipValidator ownership,
    ICurrentUser currentUser) : IQueryHandler<GetStoreOrdersQuery, PagedResult<OrderSummaryDto>>
{
    private const int MaxPageSize = 100;

    public async Task<Result<PagedResult<OrderSummaryDto>>> HandleAsync(
        GetStoreOrdersQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        string userId = currentUser.UserId
            ?? throw new ForbiddenException("An authenticated merchant is required.");

        // Admins see every store's orders.
        if (!currentUser.IsInRole("admin")
            && !await ownership.IsOwnedByAsync(query.StoreId, userId, cancellationToken))
        {
            throw new ForbiddenException("You do not manage this store.");
        }

        int page = Math.Max(1, query.Page);
        int pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        (IReadOnlyList<OrderSummaryDto> items, int total) =
            await orders.ListAsync(null, query.StoreId, null, null, page, pageSize, cancellationToken);

        return new PagedResult<OrderSummaryDto>(items, page, pageSize, total);
    }
}
