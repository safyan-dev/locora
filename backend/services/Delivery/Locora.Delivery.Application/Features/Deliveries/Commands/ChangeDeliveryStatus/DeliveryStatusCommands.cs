using FluentValidation;
using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Application.Common;
using Locora.Delivery.Application.Features.Deliveries.Dtos;
using Locora.Delivery.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;

namespace Locora.Delivery.Application.Features.Deliveries.Commands.ChangeDeliveryStatus;

public sealed record AssignCourierCommand(Guid DeliveryId, Guid CourierId) : ICommand<DeliveryDto>;

public sealed record MarkDeliveryAsPickedUpCommand(Guid DeliveryId) : ICommand<DeliveryDto>;

public sealed record MarkDeliveryAsInTransitCommand(Guid DeliveryId) : ICommand<DeliveryDto>;

public sealed record MarkDeliveryAsDeliveredCommand(Guid DeliveryId) : ICommand<DeliveryDto>;

public sealed record MarkDeliveryAsFailedCommand(Guid DeliveryId, string? Notes) : ICommand<DeliveryDto>;

internal static class CourierDeliveryAccess
{
    internal static async Task<(DeliveryEntity Delivery, Courier Courier)> RequireAssignedAsync(
        IDeliveryRepository deliveries,
        ICourierRepository couriers,
        ICurrentUser currentUser,
        Guid deliveryId,
        CancellationToken cancellationToken)
    {
        Courier courier = await CourierContext.RequireOwnedCourierAsync(couriers, currentUser, cancellationToken);

        DeliveryEntity delivery = await deliveries.GetByIdWithHistoryAsync(deliveryId, cancellationToken)
            ?? throw new NotFoundException("delivery.not_found", "Delivery was not found.");

        return delivery.CourierId != courier.Id
            ? throw new ForbiddenException("This delivery is not assigned to you.")
            : ((DeliveryEntity Delivery, Courier Courier))(delivery, courier);
    }
}

public sealed class AssignCourierCommandHandler(
    IDeliveryRepository deliveries,
    ICourierRepository couriers,
    IDateTimeProvider timeProvider,
    IValidator<AssignCourierCommand> validator) : ICommandHandler<AssignCourierCommand, DeliveryDto>
{
    public async Task<Result<DeliveryDto>> HandleAsync(
        AssignCourierCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        DeliveryEntity delivery = await deliveries.GetByIdWithHistoryAsync(command.DeliveryId, cancellationToken)
            ?? throw new NotFoundException("delivery.not_found", "Delivery was not found.");

        Courier courier = await couriers.GetByIdAsync(command.CourierId, cancellationToken)
            ?? throw new NotFoundException("courier.not_found", "Courier was not found.");

        delivery.Assign(courier, timeProvider);

        return DeliveryDto.FromDomain(delivery);
    }
}

public sealed class MarkDeliveryAsPickedUpCommandHandler(
    IDeliveryRepository deliveries,
    ICourierRepository couriers,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider) : ICommandHandler<MarkDeliveryAsPickedUpCommand, DeliveryDto>
{
    public async Task<Result<DeliveryDto>> HandleAsync(
        MarkDeliveryAsPickedUpCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        (DeliveryEntity delivery, _) = await CourierDeliveryAccess.RequireAssignedAsync(
            deliveries, couriers, currentUser, command.DeliveryId, cancellationToken);

        delivery.MarkPickedUp(timeProvider);

        return DeliveryDto.FromDomain(delivery);
    }
}

public sealed class MarkDeliveryAsInTransitCommandHandler(
    IDeliveryRepository deliveries,
    ICourierRepository couriers,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider) : ICommandHandler<MarkDeliveryAsInTransitCommand, DeliveryDto>
{
    public async Task<Result<DeliveryDto>> HandleAsync(
        MarkDeliveryAsInTransitCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        (DeliveryEntity delivery, _) = await CourierDeliveryAccess.RequireAssignedAsync(
            deliveries, couriers, currentUser, command.DeliveryId, cancellationToken);

        delivery.MarkInTransit(timeProvider);

        return DeliveryDto.FromDomain(delivery);
    }
}

public sealed class MarkDeliveryAsDeliveredCommandHandler(
    IDeliveryRepository deliveries,
    ICourierRepository couriers,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider) : ICommandHandler<MarkDeliveryAsDeliveredCommand, DeliveryDto>
{
    public async Task<Result<DeliveryDto>> HandleAsync(
        MarkDeliveryAsDeliveredCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        (DeliveryEntity delivery, Courier courier) = await CourierDeliveryAccess.RequireAssignedAsync(
            deliveries, couriers, currentUser, command.DeliveryId, cancellationToken);

        delivery.MarkDelivered(timeProvider);
        courier.SetAvailability(true);

        return DeliveryDto.FromDomain(delivery);
    }
}

public sealed class MarkDeliveryAsFailedCommandHandler(
    IDeliveryRepository deliveries,
    ICourierRepository couriers,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider) : ICommandHandler<MarkDeliveryAsFailedCommand, DeliveryDto>
{
    public async Task<Result<DeliveryDto>> HandleAsync(
        MarkDeliveryAsFailedCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        (DeliveryEntity delivery, Courier courier) = await CourierDeliveryAccess.RequireAssignedAsync(
            deliveries, couriers, currentUser, command.DeliveryId, cancellationToken);

        delivery.MarkFailed(command.Notes, timeProvider);
        courier.SetAvailability(true);

        return DeliveryDto.FromDomain(delivery);
    }
}

public sealed class AssignCourierCommandValidator : AbstractValidator<AssignCourierCommand>
{
    public AssignCourierCommandValidator()
    {
        RuleFor(x => x.DeliveryId).NotEmpty();
        RuleFor(x => x.CourierId).NotEmpty();
    }
}
