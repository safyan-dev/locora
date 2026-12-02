using CartEntity = Locora.Order.Domain.Entities.Cart;

namespace Locora.Order.Application.Abstractions;

public interface ICartRepository
{
    Task<CartEntity?> GetByCustomerIdAsync(Guid customerId, CancellationToken cancellationToken = default);

    void Add(CartEntity cart);

    /// <summary>
    /// Marks items added during this operation as new rows. The caller passes the ids that were
    /// already persisted; anything outside that set is inserted rather than updated.
    /// </summary>
    void TrackNewItems(CartEntity cart, IReadOnlySet<Guid> existingItemIds);

    void Remove(CartEntity cart);
}
