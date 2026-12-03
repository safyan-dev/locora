using Locora.Merchant.Application.Features.Merchants.Dtos;
using Locora.Merchant.Domain.Enums;
using MerchantEntity = Locora.Merchant.Domain.Entities.Merchant;

namespace Locora.Merchant.Application.Abstractions;

public interface IMerchantRepository
{
    Task<MerchantEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MerchantEntity?> GetByOwnerIdAsync(string ownerId, CancellationToken cancellationToken = default);

    Task<bool> ExistsForOwnerAsync(string ownerId, CancellationToken cancellationToken = default);

    /// <summary>Name-ordered page; a null status lists every merchant regardless of lifecycle.</summary>
    Task<(IReadOnlyList<MerchantDto> Items, int TotalCount)> ListAsync(
        int page,
        int pageSize,
        MerchantStatus? status,
        CancellationToken cancellationToken = default);

    void Add(MerchantEntity merchant);
}
