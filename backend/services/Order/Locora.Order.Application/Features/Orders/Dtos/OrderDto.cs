using Locora.Order.Domain.Enums;
using OrderEntity = Locora.Order.Domain.Entities.Order;

namespace Locora.Order.Application.Features.Orders.Dtos;

public sealed record OrderItemDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public sealed record OrderDto(
    Guid Id,
    Guid CustomerId,
    Guid StoreId,
    string OrderNumber,
    OrderStatus Status,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal TotalAmount,
    string DeliveryAddress,
    string? CustomerNotes,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<OrderItemDto> Items)
{
    public static OrderDto FromDomain(OrderEntity order)
    {
        ArgumentNullException.ThrowIfNull(order);

        IReadOnlyList<OrderItemDto> items = [.. order.Items
            .Select(item => new OrderItemDto(
                item.Id,
                item.ProductId,
                item.ProductName,
                item.UnitPrice,
                item.Quantity,
                item.LineTotal))];

        return new OrderDto(
            order.Id,
            order.CustomerId,
            order.StoreId,
            order.OrderNumber,
            order.Status,
            order.Subtotal,
            order.DeliveryFee,
            order.TotalAmount,
            order.DeliveryAddress,
            order.CustomerNotes,
            order.CreatedAt,
            order.UpdatedAt,
            items);
    }
}
