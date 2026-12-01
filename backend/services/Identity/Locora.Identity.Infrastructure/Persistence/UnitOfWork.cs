using Locora.SharedKernel.Abstractions.Persistence;

namespace Locora.Identity.Infrastructure.Persistence;

internal sealed class UnitOfWork(IdentityDbContext dbContext) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
