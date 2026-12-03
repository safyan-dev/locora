using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Locora.Delivery.Infrastructure.Persistence.Repositories;

internal sealed class CourierRepository(DeliveryDbContext dbContext) : ICourierRepository
{
    public Task<Courier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Couriers.FirstOrDefaultAsync(courier => courier.Id == id, cancellationToken);

    public Task<Courier?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Couriers.FirstOrDefaultAsync(courier => courier.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Courier>> ListAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Couriers
            .AsNoTracking()
            .OrderBy(courier => courier.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Courier>> ListByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default) =>
        ids.Count == 0
            ? []
            : await dbContext.Couriers
                .AsNoTracking()
                .Where(courier => ids.Contains(courier.Id))
                .ToListAsync(cancellationToken);

    public void Add(Courier courier) => dbContext.Couriers.Add(courier);
}
