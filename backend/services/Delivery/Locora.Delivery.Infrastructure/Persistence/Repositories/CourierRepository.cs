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

    public void Add(Courier courier) => dbContext.Couriers.Add(courier);
}
