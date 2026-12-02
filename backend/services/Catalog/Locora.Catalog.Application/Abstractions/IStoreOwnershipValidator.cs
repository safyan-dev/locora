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
}
