using Locora.Order.Application.Abstractions;
using Locora.SharedKernel.Abstractions.Security;
using Microsoft.Extensions.Configuration;

namespace Locora.Order.Infrastructure.Ownership;

/// <summary>
/// Answers ownership from the local store projection fed by merchant service events.
/// Configuration remains a fallback for stores created before the projection existed.
/// Admins manage every store by definition, so ownership does not apply to them.
/// </summary>
public sealed class StoreOwnershipValidator(
    OrderDbContext dbContext,
    IConfiguration configuration,
    ICurrentUser currentUser)
    : IStoreOwnershipValidator
{
    public async Task<bool> IsOwnedByAsync(
        Guid storeId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.IsInRole("admin"))
        {
            return true;
        }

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

        string? configured = configuration[$"Order:StoreOwners:{storeId}"];

        return string.Equals(configured, userId, StringComparison.Ordinal);
    }

    /// <summary>
    /// Reads the merchant lifecycle from the local projection. Stores without a projected row
    /// (created before the projection existed) are not blocked — matching the ownership fallback.
    /// </summary>
    public async Task<bool> IsSuspendedAsync(Guid storeId, CancellationToken cancellationToken = default)
    {
        if (currentUser.IsInRole("admin"))
        {
            return false;
        }

        var ownedStore = await dbContext.Set<Domain.Entities.OwnedStore>()
            .FindAsync([storeId], cancellationToken);

        return ownedStore is { MerchantStatus: Domain.Entities.OwnedMerchantStatus.Suspended };
    }

    /// <summary>
    /// Reads the storefront flag from the local projection. Stores without a projected row
    /// (created before the projection existed) are treated as open — matching the fallback
    /// behaviour of the ownership check, so a projection gap cannot take a store offline.
    /// </summary>
    public async Task<bool> IsOpenAsync(Guid storeId, CancellationToken cancellationToken = default)
    {
        var ownedStore = await dbContext.Set<Domain.Entities.OwnedStore>()
            .FindAsync([storeId], cancellationToken);

        return ownedStore?.IsOpen ?? true;
    }
}
