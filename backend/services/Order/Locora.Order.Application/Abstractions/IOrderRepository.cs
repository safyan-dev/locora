using Locora.Order.Application.Features.Orders.Dtos;
using Locora.Order.Domain.Enums;
using OrderEntity = Locora.Order.Domain.Entities.Order;

namespace Locora.Order.Application.Abstractions;

public interface IOrderRepository
{
    Task<OrderEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<OrderEntity?> GetByIdWithItemsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<OrderSummaryDto> Items, int TotalCount)> ListAsync(
        Guid? customerId,
        Guid? storeId,
        OrderStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    void Add(OrderEntity order);
}
