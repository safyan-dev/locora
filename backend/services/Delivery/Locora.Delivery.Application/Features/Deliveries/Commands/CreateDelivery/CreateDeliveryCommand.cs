using FluentValidation;
using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Application.Features.Deliveries.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;

namespace Locora.Delivery.Application.Features.Deliveries.Commands.CreateDelivery;

public sealed record CreateDeliveryCommand(Guid OrderId, string PickupAddress, string DeliveryAddress)
    : ICommand<DeliveryDto>;

public sealed class CreateDeliveryCommandValidator : AbstractValidator<CreateDeliveryCommand>
{
    public CreateDeliveryCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.PickupAddress).NotEmpty().MaximumLength(300);
        RuleFor(x => x.DeliveryAddress).NotEmpty().MaximumLength(300);
    }
}

public sealed class CreateDeliveryCommandHandler(
    IDeliveryRepository deliveries,
    IDateTimeProvider timeProvider,
    IValidator<CreateDeliveryCommand> validator) : ICommandHandler<CreateDeliveryCommand, DeliveryDto>
{
    public async Task<Result<DeliveryDto>> HandleAsync(
        CreateDeliveryCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        if (await deliveries.ExistsForOrderAsync(command.OrderId, cancellationToken))
        {
            throw new DomainException("delivery.already_exists", "A delivery already exists for this order.");
        }

        var delivery = DeliveryEntity.Create(
            command.OrderId,
            command.PickupAddress,
            command.DeliveryAddress,
            timeProvider);

        deliveries.Add(delivery);

        return DeliveryDto.FromDomain(delivery);
    }
}
