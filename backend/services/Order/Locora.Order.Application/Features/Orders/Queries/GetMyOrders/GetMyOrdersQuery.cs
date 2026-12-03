using Locora.Order.Application.Abstractions;
using Locora.Order.Application.Common;
using Locora.Order.Application.Features.Orders.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Results;

namespace Locora.Order.Application.Features.Orders.Queries.GetMyOrders;

public sealed record GetMyOrdersQuery(int Page = 1, int PageSize = 20) : IQuery<PagedResult<OrderSummaryDto>>;

public sealed class GetMyOrdersQueryHandler(IOrderRepository orders, ICurrentUser currentUser)
    : IQueryHandler<GetMyOrdersQuery, PagedResult<OrderSummaryDto>>
{
    private const int MaxPageSize = 100;

    public async Task<Result<PagedResult<OrderSummaryDto>>> HandleAsync(
        GetMyOrdersQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        Guid customerId = CustomerContext.RequireCustomerId(currentUser);
        int page = Math.Max(1, query.Page);
        int pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        (IReadOnlyList<OrderSummaryDto> items, int total) =
            await orders.ListAsync(customerId, null, null, null, page, pageSize, cancellationToken);

        return new PagedResult<OrderSummaryDto>(items, page, pageSize, total);
    }
}
