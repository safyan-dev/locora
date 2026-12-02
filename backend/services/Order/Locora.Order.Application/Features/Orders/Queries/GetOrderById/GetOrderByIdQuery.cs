using Locora.Order.Application.Abstractions;
using Locora.Order.Application.Features.Orders.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using OrderEntity = Locora.Order.Domain.Entities.Order;

namespace Locora.Order.Application.Features.Orders.Queries.GetOrderById;

public sealed record GetOrderByIdQuery(Guid OrderId) : IQuery<OrderDto>;

public sealed class GetOrderByIdQueryHandler(
    IOrderRepository orders,
    IStoreOwnershipValidator ownership,
    ICurrentUser currentUser) : IQueryHandler<GetOrderByIdQuery, OrderDto>
{
    public async Task<Result<OrderDto>> HandleAsync(
        GetOrderByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        OrderEntity order = await orders.GetByIdWithItemsAsync(query.OrderId, cancellationToken)
            ?? throw new NotFoundException("order.not_found", "Order was not found.");

        string? userId = currentUser.UserId;
        bool isCustomer = userId is not null
            && Guid.TryParse(userId, out Guid customerId)
            && order.CustomerId == customerId;
        bool isMerchant = userId is not null
            && currentUser.IsInRole("merchant")
            && await ownership.IsOwnedByAsync(order.StoreId, userId, cancellationToken);

        return !isCustomer && !isMerchant && !currentUser.IsInRole("admin")
            ? throw new ForbiddenException("You are not allowed to view this order.")
            : (Result<OrderDto>)OrderDto.FromDomain(order);
    }
}
