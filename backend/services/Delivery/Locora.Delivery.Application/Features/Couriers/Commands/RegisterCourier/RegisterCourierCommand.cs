using FluentValidation;
using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Application.Common;
using Locora.Delivery.Application.Features.Couriers.Dtos;
using Locora.Delivery.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;

namespace Locora.Delivery.Application.Features.Couriers.Commands.RegisterCourier;

public sealed record RegisterCourierCommand(string Name, string PhoneNumber) : ICommand<CourierDto>;

public sealed class RegisterCourierCommandValidator : AbstractValidator<RegisterCourierCommand>
{
    public RegisterCourierCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
    }
}

public sealed class RegisterCourierCommandHandler(
    ICourierRepository couriers,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<RegisterCourierCommand> validator) : ICommandHandler<RegisterCourierCommand, CourierDto>
{
    public async Task<Result<CourierDto>> HandleAsync(
        RegisterCourierCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        Guid userId = CourierContext.RequireCourierId(currentUser);

        if (await couriers.GetByUserIdAsync(userId, cancellationToken) is not null)
        {
            throw new DomainException("courier.already_registered", "A courier profile already exists for this account.");
        }

        var courier = Courier.Register(userId, command.Name, command.PhoneNumber, timeProvider);
        couriers.Add(courier);

        return CourierDto.FromDomain(courier);
    }
}
