using CartEntity = Locora.Order.Domain.Entities.Cart;

namespace Locora.Order.Application.Abstractions;

public interface ICartRepository
{
    Task<CartEntity?> GetByCustomerIdAsync(Guid customerId, CancellationToken cancellationToken = default);

    void Add(CartEntity cart);

    void Remove(CartEntity cart);
}
