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
}
