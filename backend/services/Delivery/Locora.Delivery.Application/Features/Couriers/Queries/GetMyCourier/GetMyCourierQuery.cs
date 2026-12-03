using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Application.Common;
using Locora.Delivery.Application.Features.Couriers.Dtos;
using Locora.Delivery.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Results;

namespace Locora.Delivery.Application.Features.Couriers.Queries.GetMyCourier;

public sealed record GetMyCourierQuery : IQuery<CourierDto>;

/// <summary>
/// The signed-in courier's own profile. A 404 means the account has not registered as a
/// courier yet, which is the frontend's cue to offer self-registration.
/// </summary>
public sealed class GetMyCourierQueryHandler(ICourierRepository couriers, ICurrentUser currentUser)
    : IQueryHandler<GetMyCourierQuery, CourierDto>
{
    public async Task<Result<CourierDto>> HandleAsync(
        GetMyCourierQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        Courier courier = await CourierContext.RequireOwnedCourierAsync(couriers, currentUser, cancellationToken);

        return CourierDto.FromDomain(courier);
    }
}
