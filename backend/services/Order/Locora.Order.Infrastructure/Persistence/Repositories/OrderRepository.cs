using Locora.Order.Application.Abstractions;
using Locora.Order.Application.Features.Orders.Dtos;
using Microsoft.EntityFrameworkCore;
using OrderEntity = Locora.Order.Domain.Entities.Order;

namespace Locora.Order.Infrastructure.Persistence.Repositories;

internal sealed class OrderRepository(OrderDbContext dbContext) : IOrderRepository
{
    public Task<OrderEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Orders.FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public Task<OrderEntity?> GetByIdWithItemsAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Orders
            .Include(order => order.Items)
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<OrderSummaryDto> Items, int TotalCount)> ListAsync(
        Guid? customerId,
        Guid? storeId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<OrderEntity> query = dbContext.Orders.AsNoTracking();

        if (customerId.HasValue && customerId.Value != Guid.Empty)
        {
            query = query.Where(order => order.CustomerId == customerId.Value);
        }

        if (storeId.HasValue && storeId.Value != Guid.Empty)
        {
            query = query.Where(order => order.StoreId == storeId.Value);
        }

        int total = await query.CountAsync(cancellationToken);

        List<OrderSummaryDto> items = await query
            .OrderByDescending(order => order.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(order => new OrderSummaryDto(
                order.Id,
                order.OrderNumber,
                order.StoreId,
                order.Status,
                order.TotalAmount,
                order.CreatedAt))
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public void Add(OrderEntity order) => dbContext.Orders.Add(order);
}
