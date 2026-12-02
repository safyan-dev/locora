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

    /// <summary>
    /// Marks items added during this operation as new rows.
    ///
    /// EF classifies a child with a set Guid key as an existing row, so appending to a tracked
    /// cart would emit a zero-row UPDATE. The caller passes the ids that were already persisted,
    /// and everything outside that set is a genuine insert.
    /// </summary>
    public void TrackNewItems(Cart cart, IReadOnlySet<Guid> existingItemIds)
    {
        ArgumentNullException.ThrowIfNull(cart);
        ArgumentNullException.ThrowIfNull(existingItemIds);

        foreach (CartItem item in cart.Items)
        {
            if (!existingItemIds.Contains(item.Id))
            {
                dbContext.Entry(item).State = EntityState.Added;
            }
        }
    }

    public void Remove(Cart cart) => dbContext.Carts.Remove(cart);
}
