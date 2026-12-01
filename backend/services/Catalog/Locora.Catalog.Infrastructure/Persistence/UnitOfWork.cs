using Locora.SharedKernel.Abstractions.Persistence;

namespace Locora.Catalog.Infrastructure.Persistence;

internal sealed class UnitOfWork(CatalogDbContext dbContext) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
