using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Domain.Entities;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Exceptions;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;

namespace Locora.Delivery.Application.Common;

/// <summary>
/// Read access to a single delivery: admins see everything, the assigned courier sees its own
/// jobs, and the customer who placed the order tracks it. Everyone else is refused.
/// </summary>
internal static class DeliveryReadAccess
{
    internal static async Task EnsureCanReadAsync(
        DeliveryEntity delivery,
        ICourierRepository couriers,
        IOrderOwnershipValidator orderOwnership,
        ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        if (currentUser.IsInRole("admin"))
        {
            return;
        }

        Guid userId = CourierContext.RequireCourierId(currentUser);

        Courier? courier = await couriers.GetByUserIdAsync(userId, cancellationToken);

        if (courier is not null && delivery.CourierId == courier.Id)
        {
            return;
        }

        if (await orderOwnership.IsOwnedByAsync(delivery.OrderId, userId.ToString(), cancellationToken))
        {
            return;
        }

        throw new ForbiddenException("You do not have access to this delivery.");
    }
}
