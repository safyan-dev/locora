namespace Locora.Catalog.Application.Abstractions;

/// <summary>
/// Answers "does this user own this store?".
/// </summary>
/// <remarks>
/// The store lives in the Merchant service. This phase has no cross-service communication,
/// so the development implementation resolves ownership from configuration. When store
/// lookup becomes available it is replaced here, and no handler changes.
/// </remarks>
public interface IStoreOwnershipValidator
{
    Task<bool> IsOwnedByAsync(Guid storeId, string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Answers "must this store's merchant be blocked from operating?". Suspended merchants
    /// must not act as active merchants; admins bypass the check.
    /// </summary>
    Task<bool> IsSuspendedAsync(Guid storeId, CancellationToken cancellationToken = default);
}
