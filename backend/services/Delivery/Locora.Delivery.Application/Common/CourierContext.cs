using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Domain.Entities;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Exceptions;

namespace Locora.Delivery.Application.Common;

internal static class CourierContext
{
    internal static Guid RequireCourierId(ICurrentUser currentUser)
    {
        string userId = currentUser.UserId
            ?? throw new ForbiddenException("An authenticated courier is required.");

        return Guid.TryParse(userId, out Guid parsed)
            ? parsed
            : throw new ForbiddenException("The current user identifier is not a valid courier id.");
    }

    internal static async Task<Courier> RequireOwnedCourierAsync(
        ICourierRepository couriers,
        ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        Guid userId = RequireCourierId(currentUser);

        Courier courier = await couriers.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("courier.not_found", "No courier profile is linked to this account.");

        courier.EnsureOwnedBy(userId);

        return courier;
    }
}
