using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Exceptions;

namespace Locora.Order.Application.Common;

internal static class CustomerContext
{
    internal static Guid RequireCustomerId(ICurrentUser currentUser)
    {
        string userId = currentUser.UserId
            ?? throw new ForbiddenException("An authenticated customer is required.");

        return Guid.TryParse(userId, out Guid parsed)
            ? parsed
            : throw new ForbiddenException("The current user identifier is not a valid customer id.");
    }
}
