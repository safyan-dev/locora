using Locora.Order.Domain.Enums;
using OrderEntity = Locora.Order.Domain.Entities.Order;

namespace Locora.Order.Application.Features.Orders.Dtos;

/// <summary>
/// Listing projection: orders in a list do not need their full item collection.
/// </summary>
public sealed record OrderSummaryDto(
    Guid Id,
    string OrderNumber,
    Guid StoreId,
    OrderStatus Status,
    decimal TotalAmount,
    DateTimeOffset CreatedAt)
{
    public static OrderSummaryDto FromDomain(OrderEntity order)
    {
        ArgumentNullException.ThrowIfNull(order);

        return new OrderSummaryDto(
            order.Id,
            order.OrderNumber,
            order.StoreId,
            order.Status,
            order.TotalAmount,
            order.CreatedAt);
    }
}
