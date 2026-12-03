namespace Locora.Delivery.Application.Abstractions;

/// <summary>
/// Answers "does this user own this order" from the local order-ownership projection, mirroring
/// the store-ownership validator in the catalog and order services.
/// </summary>
public interface IOrderOwnershipValidator
{
    Task<bool> IsOwnedByAsync(Guid orderId, string userId, CancellationToken cancellationToken = default);
}
