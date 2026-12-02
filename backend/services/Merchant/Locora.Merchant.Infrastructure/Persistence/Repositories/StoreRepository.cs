using Locora.Merchant.Application.Abstractions;
using Locora.Merchant.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Locora.Merchant.Infrastructure.Persistence.Repositories;

public sealed class StoreRepository(MerchantDbContext dbContext) : IStoreRepository
{
    public Task<Store?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Stores.FirstOrDefaultAsync(store => store.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Store>> GetByMerchantIdAsync(
        Guid merchantId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Stores
            .AsNoTracking()
            .Where(store => store.MerchantId == merchantId)
            .OrderBy(store => store.Name)
            .ToListAsync(cancellationToken);

    public void Add(Store store) => dbContext.Stores.Add(store);
}
