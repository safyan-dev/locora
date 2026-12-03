using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Application.Common;
using Locora.Delivery.Application.Features.Deliveries.Dtos;
using Locora.Delivery.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;

namespace Locora.Delivery.Application.Features.Deliveries.Queries.GetDelivery;

public sealed record GetDeliveryByIdQuery(Guid DeliveryId) : IQuery<DeliveryDto>;

public sealed record GetDeliveryByOrderIdQuery(Guid OrderId) : IQuery<DeliveryDto>;

public sealed record GetDeliveryHistoryQuery(Guid DeliveryId) : IQuery<IReadOnlyList<DeliveryStatusHistoryDto>>;

public sealed record GetCourierDeliveriesQuery : IQuery<IReadOnlyList<DeliveryDto>>;

public sealed class GetDeliveryByIdQueryHandler(
    IDeliveryRepository deliveries,
    ICourierRepository couriers,
    IOrderOwnershipValidator orderOwnership,
    ICurrentUser currentUser) : IQueryHandler<GetDeliveryByIdQuery, DeliveryDto>
{
    public async Task<Result<DeliveryDto>> HandleAsync(
        GetDeliveryByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        DeliveryEntity delivery = await deliveries.GetByIdWithHistoryAsync(query.DeliveryId, cancellationToken)
            ?? throw new NotFoundException("delivery.not_found", "Delivery was not found.");

        await DeliveryReadAccess.EnsureCanReadAsync(delivery, couriers, orderOwnership, currentUser, cancellationToken);

        Courier? courier = delivery.CourierId is null
            ? null
            : await couriers.GetByIdAsync(delivery.CourierId.Value, cancellationToken);

        return DeliveryDto.FromDomain(delivery, courier);
    }
}

public sealed class GetDeliveryByOrderIdQueryHandler(
    IDeliveryRepository deliveries,
    ICourierRepository couriers,
    IOrderOwnershipValidator orderOwnership,
    ICurrentUser currentUser) : IQueryHandler<GetDeliveryByOrderIdQuery, DeliveryDto>
{
    public async Task<Result<DeliveryDto>> HandleAsync(
        GetDeliveryByOrderIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        DeliveryEntity delivery = await deliveries.GetByOrderIdAsync(query.OrderId, cancellationToken)
            ?? throw new NotFoundException("delivery.not_found", "No delivery exists for this order.");

        await DeliveryReadAccess.EnsureCanReadAsync(delivery, couriers, orderOwnership, currentUser, cancellationToken);

        Courier? courier = delivery.CourierId is null
            ? null
            : await couriers.GetByIdAsync(delivery.CourierId.Value, cancellationToken);

        return DeliveryDto.FromDomain(delivery, courier);
    }
}

public sealed class GetDeliveryHistoryQueryHandler(
    IDeliveryRepository deliveries,
    ICourierRepository couriers,
    IOrderOwnershipValidator orderOwnership,
    ICurrentUser currentUser) : IQueryHandler<GetDeliveryHistoryQuery, IReadOnlyList<DeliveryStatusHistoryDto>>
{
    public async Task<Result<IReadOnlyList<DeliveryStatusHistoryDto>>> HandleAsync(
        GetDeliveryHistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        DeliveryEntity delivery = await deliveries.GetByIdWithHistoryAsync(query.DeliveryId, cancellationToken)
            ?? throw new NotFoundException("delivery.not_found", "Delivery was not found.");

        await DeliveryReadAccess.EnsureCanReadAsync(delivery, couriers, orderOwnership, currentUser, cancellationToken);

        IReadOnlyList<DeliveryStatusHistoryDto> history = DeliveryDto.FromDomain(delivery).History;

        return Result.Success(history);
    }
}

public sealed class GetCourierDeliveriesQueryHandler(
    IDeliveryRepository deliveries,
    ICourierRepository couriers,
    ICurrentUser currentUser) : IQueryHandler<GetCourierDeliveriesQuery, IReadOnlyList<DeliveryDto>>
{
    public async Task<Result<IReadOnlyList<DeliveryDto>>> HandleAsync(
        GetCourierDeliveriesQuery query,
        CancellationToken cancellationToken = default)
    {
        Courier courier = await CourierContext.RequireOwnedCourierAsync(couriers, currentUser, cancellationToken);

        IReadOnlyList<DeliveryEntity> items = await deliveries.GetByCourierIdAsync(courier.Id, cancellationToken);
        IReadOnlyList<DeliveryDto> dtos = [.. items.Select(delivery => DeliveryDto.FromDomain(delivery, courier, includeHistory: false))];

        return Result.Success(dtos);
    }
}
