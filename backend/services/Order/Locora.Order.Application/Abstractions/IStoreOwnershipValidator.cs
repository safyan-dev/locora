namespace Locora.Order.Application.Abstractions;

/// <summary>
/// Answers "does this user own this store?" for merchant-side order operations.
/// </summary>
/// <remarks>
/// Store ownership lives in the Merchant service; the development implementation resolves it
/// from configuration until cross-service lookup is introduced.
/// </remarks>
public interface IStoreOwnershipValidator
{
    Task<bool> IsOwnedByAsync(Guid storeId, string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Answers "must this store's merchant be blocked from operating?". Suspended merchants
    /// must not accept orders or run their fulfilment flow; admins bypass the check.
    /// </summary>
    Task<bool> IsSuspendedAsync(Guid storeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Answers "is this store open for business?". Closed stores must not take new orders.
    /// </summary>
    Task<bool> IsOpenAsync(Guid storeId, CancellationToken cancellationToken = default);
}
