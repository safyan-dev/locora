using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Application.Features.Deliveries.Dtos;
using Locora.Delivery.Domain.Entities;
using Locora.Delivery.Domain.Enums;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;

namespace Locora.Delivery.Application.Features.Deliveries.Queries.ListDeliveries;

public sealed record ListDeliveriesQuery(DeliveryStatus? Status, int Page = 1, int PageSize = 20)
    : IQuery<PagedResult<DeliveryDto>>;

/// <summary>
/// Every delivery on the platform, newest first. Admin-console only: this crosses courier
/// boundaries, so no other role may call it.
/// </summary>
public sealed class ListDeliveriesQueryHandler(
    IDeliveryRepository deliveries,
    ICourierRepository couriers,
    ICurrentUser currentUser) : IQueryHandler<ListDeliveriesQuery, PagedResult<DeliveryDto>>
{
    private const int MaxPageSize = 100;

    public async Task<Result<PagedResult<DeliveryDto>>> HandleAsync(
        ListDeliveriesQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!currentUser.IsInRole("admin"))
        {
            throw new ForbiddenException("Only admins can list all deliveries.");
        }

        int page = Math.Max(1, query.Page);
        int pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        (IReadOnlyList<DeliveryEntity> items, int total) = await deliveries.ListAsync(
            page,
            pageSize,
            query.Status,
            cancellationToken);

        HashSet<Guid> courierIds =
            [.. items.Where(delivery => delivery.CourierId.HasValue).Select(delivery => delivery.CourierId!.Value)];

        IReadOnlyDictionary<Guid, Courier> courierById = (await couriers
            .ListByIdsAsync(courierIds, cancellationToken))
            .ToDictionary(courier => courier.Id);

        List<DeliveryDto> rows =
            [.. items.Select(delivery => DeliveryDto.FromDomain(
                delivery,
                delivery.CourierId.HasValue ? courierById.GetValueOrDefault(delivery.CourierId.Value) : null,
                includeHistory: false))];

        return new PagedResult<DeliveryDto>(rows, page, pageSize, total);
    }
}
