using Locora.Merchant.Domain.Entities;

namespace Locora.Merchant.Application.Abstractions;

public interface IStoreRepository
{
    Task<Store?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Store>> GetByMerchantIdAsync(Guid merchantId, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Store> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    void Add(Store store);
}
