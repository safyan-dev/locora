using Locora.SharedKernel.Abstractions.Persistence;

namespace Locora.Merchant.Infrastructure.Persistence;

internal sealed class UnitOfWork(MerchantDbContext dbContext) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
