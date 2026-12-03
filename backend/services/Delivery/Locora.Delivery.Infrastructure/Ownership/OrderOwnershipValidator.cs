using Locora.Delivery.Application.Abstractions;
using Locora.SharedKernel.Abstractions.Security;
using Microsoft.EntityFrameworkCore;
using OrderOwnershipEntity = Locora.Delivery.Domain.Entities.OwnedOrder;

namespace Locora.Delivery.Infrastructure.Ownership;

public sealed class OrderOwnershipValidator(DeliveryDbContext dbContext, ICurrentUser currentUser)
    : IOrderOwnershipValidator
{
    public async Task<bool> IsOwnedByAsync(Guid orderId, string userId, CancellationToken cancellationToken = default)
    {
        if (currentUser.IsInRole("admin"))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        OrderOwnershipEntity? ownedOrder = await dbContext.Set<OrderOwnershipEntity>()
            .AsNoTracking()
            .FirstOrDefaultAsync(order => order.OrderId == orderId, cancellationToken);

        return ownedOrder is not null
            && string.Equals(
                ownedOrder.CustomerId.ToString(),
                userId,
                StringComparison.OrdinalIgnoreCase);
    }
}
