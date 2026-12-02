using Locora.Catalog.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Locora.Catalog.Infrastructure.Ownership;

/// <summary>
/// Answers ownership from the local store projection fed by merchant service events.
/// Configuration remains a fallback for stores created before the projection existed.
/// </summary>
public sealed class StoreOwnershipValidator(CatalogDbContext dbContext, IConfiguration configuration)
    : IStoreOwnershipValidator
{
    public async Task<bool> IsOwnedByAsync(
        Guid storeId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        var ownedStore = await dbContext.Set<Domain.Entities.OwnedStore>()
            .FindAsync([storeId], cancellationToken);

        if (ownedStore is not null)
        {
            return string.Equals(ownedStore.OwnerId, userId, StringComparison.Ordinal);
        }

        string? configured = configuration[$"Catalog:StoreOwners:{storeId}"];

        return string.Equals(configured, userId, StringComparison.Ordinal);
    }
}
