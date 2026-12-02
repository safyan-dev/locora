using Locora.Order.Application.Features.Orders.Dtos;
using OrderEntity = Locora.Order.Domain.Entities.Order;

namespace Locora.Order.Application.Abstractions;

public interface IOrderRepository
{
    Task<OrderEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<OrderEntity?> GetByIdWithItemsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<OrderSummaryDto> Items, int TotalCount)> ListAsync(
        Guid? customerId,
        Guid? storeId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    void Add(OrderEntity order);
}
