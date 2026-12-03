using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Application.Features.Couriers.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;

namespace Locora.Delivery.Application.Features.Couriers.Queries.ListCouriers;

public sealed record ListCouriersQuery : IQuery<IReadOnlyList<CourierDto>>;

/// <summary>
/// Every registered courier, for dispatch: the assign-delivery flow needs a picker, not a
/// pasted GUID.
/// </summary>
public sealed class ListCouriersQueryHandler(ICourierRepository couriers)
    : IQueryHandler<ListCouriersQuery, IReadOnlyList<CourierDto>>
{
    public async Task<Result<IReadOnlyList<CourierDto>>> HandleAsync(
        ListCouriersQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        IReadOnlyList<CourierDto> items = [.. (await couriers.ListAsync(cancellationToken)).Select(CourierDto.FromDomain)];

        return Result.Success(items);
    }
}
