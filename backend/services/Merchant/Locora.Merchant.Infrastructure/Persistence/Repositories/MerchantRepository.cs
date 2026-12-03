using Locora.Merchant.Application.Abstractions;
using Locora.Merchant.Application.Features.Merchants.Dtos;
using Locora.Merchant.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using MerchantEntity = Locora.Merchant.Domain.Entities.Merchant;

namespace Locora.Merchant.Infrastructure.Persistence.Repositories;

public sealed class MerchantRepository(MerchantDbContext dbContext) : IMerchantRepository
{
    public Task<MerchantEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Merchants.FirstOrDefaultAsync(merchant => merchant.Id == id, cancellationToken);

    public Task<MerchantEntity?> GetByOwnerIdAsync(string ownerId, CancellationToken cancellationToken = default) =>
        dbContext.Merchants.FirstOrDefaultAsync(merchant => merchant.OwnerId == ownerId, cancellationToken);

    public Task<bool> ExistsForOwnerAsync(string ownerId, CancellationToken cancellationToken = default) =>
        dbContext.Merchants.AnyAsync(merchant => merchant.OwnerId == ownerId, cancellationToken);

    public async Task<(IReadOnlyList<MerchantDto> Items, int TotalCount)> ListAsync(
        int page,
        int pageSize,
        MerchantStatus? status,
        CancellationToken cancellationToken = default)
    {
        IOrderedQueryable<MerchantEntity> query = dbContext.Merchants
            .AsNoTracking()
            .Where(merchant => status == null || merchant.Status == status)
            .OrderBy(merchant => merchant.Name);

        int total = await query.CountAsync(cancellationToken);

        List<MerchantEntity> items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items.Select(MerchantDto.FromDomain).ToList(), total);
    }

    public void Add(MerchantEntity merchant) => dbContext.Merchants.Add(merchant);
}
