using Locora.Order.Application.Abstractions;
using Locora.Order.Application.Features.Orders.Dtos;
using Locora.Order.Domain.Enums;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;

namespace Locora.Order.Application.Features.Orders.Queries.ListOrders;

public sealed record ListOrdersQuery(OrderStatus? Status, string? Search, int Page = 1, int PageSize = 20)
    : IQuery<PagedResult<OrderSummaryDto>>;

/// <summary>
/// Every order on the platform, newest first. Admin-console only: this crosses store
/// boundaries, so no other role may call it.
/// </summary>
public sealed class ListOrdersQueryHandler(
    IOrderRepository orders,
    ICurrentUser currentUser) : IQueryHandler<ListOrdersQuery, PagedResult<OrderSummaryDto>>
{
    private const int MaxPageSize = 100;

    public async Task<Result<PagedResult<OrderSummaryDto>>> HandleAsync(
        ListOrdersQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!currentUser.IsInRole("admin"))
        {
            throw new ForbiddenException("Only admins can list all orders.");
        }

        int page = Math.Max(1, query.Page);
        int pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        (IReadOnlyList<OrderSummaryDto> items, int total) = await orders.ListAsync(
            null,
            null,
            query.Status,
            string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            page,
            pageSize,
            cancellationToken);

        return new PagedResult<OrderSummaryDto>(items, page, pageSize, total);
    }
}
