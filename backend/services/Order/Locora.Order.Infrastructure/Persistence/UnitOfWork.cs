using Locora.SharedKernel.Abstractions.Persistence;

namespace Locora.Order.Infrastructure.Persistence;

internal sealed class UnitOfWork(OrderDbContext dbContext) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
