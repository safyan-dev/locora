using Locora.Merchant.Application.Features.Merchants.Dtos;
using MerchantEntity = Locora.Merchant.Domain.Entities.Merchant;

namespace Locora.Merchant.Application.Abstractions;

public interface IMerchantRepository
{
    Task<MerchantEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MerchantEntity?> GetByOwnerIdAsync(string ownerId, CancellationToken cancellationToken = default);

    Task<bool> ExistsForOwnerAsync(string ownerId, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<MerchantDto> Items, int TotalCount)> GetActiveAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    void Add(MerchantEntity merchant);
}
