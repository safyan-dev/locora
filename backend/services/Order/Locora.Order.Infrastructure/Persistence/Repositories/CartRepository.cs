using Locora.Order.Application.Abstractions;
using Locora.Order.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Locora.Order.Infrastructure.Persistence.Repositories;

internal sealed class CartRepository(OrderDbContext dbContext) : ICartRepository
{
    public Task<Cart?> GetByCustomerIdAsync(
        Guid customerId,
        CancellationToken cancellationToken = default) =>
        dbContext.Carts
            .Include(cart => cart.Items)
            .FirstOrDefaultAsync(cart => cart.CustomerId == customerId, cancellationToken);

    public void Add(Cart cart) => dbContext.Carts.Add(cart);

    public void Remove(Cart cart) => dbContext.Carts.Remove(cart);
}
