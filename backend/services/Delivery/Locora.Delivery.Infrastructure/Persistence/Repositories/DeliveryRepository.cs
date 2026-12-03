using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;

namespace Locora.Delivery.Infrastructure.Persistence.Repositories;

internal sealed class DeliveryRepository(DeliveryDbContext dbContext) : IDeliveryRepository
{
    public Task<DeliveryEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Deliveries.FirstOrDefaultAsync(delivery => delivery.Id == id, cancellationToken);

    public Task<DeliveryEntity?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        dbContext.Deliveries
            .Include(delivery => delivery.History)
            .FirstOrDefaultAsync(delivery => delivery.OrderId == orderId, cancellationToken);

    public Task<DeliveryEntity?> GetByIdWithHistoryAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        dbContext.Deliveries
            .Include(delivery => delivery.History)
            .FirstOrDefaultAsync(delivery => delivery.Id == id, cancellationToken);

    public Task<bool> ExistsForOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        dbContext.Deliveries.AnyAsync(delivery => delivery.OrderId == orderId, cancellationToken);

    public async Task<IReadOnlyList<DeliveryEntity>> GetByCourierIdAsync(
        Guid courierId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Deliveries
            .AsNoTracking()
            .Where(delivery => delivery.CourierId == courierId)
            .OrderByDescending(delivery => delivery.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<DeliveryEntity> Items, int TotalCount)> ListAsync(
        int page,
        int pageSize,
        DeliveryStatus? status,
        CancellationToken cancellationToken = default)
    {
        IQueryable<DeliveryEntity> query = dbContext.Deliveries.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(delivery => delivery.Status == status.Value);
        }

        int total = await query.CountAsync(cancellationToken);

        List<DeliveryEntity> items = await query
            .OrderByDescending(delivery => delivery.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public void Add(DeliveryEntity delivery) => dbContext.Deliveries.Add(delivery);
}
