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

    public async Task<(IReadOnlyList<Store> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IOrderedQueryable<Store> query = dbContext.Stores
            .AsNoTracking()
            .OrderBy(store => store.Name);

        int total = await query.CountAsync(cancellationToken);

        List<Store> items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public void Add(Store store) => dbContext.Stores.Add(store);
}
