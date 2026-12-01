using Locora.SharedKernel.Abstractions.Persistence;

namespace Locora.Delivery.Infrastructure.Persistence;

internal sealed class UnitOfWork(DeliveryDbContext dbContext) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
