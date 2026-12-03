using FluentValidation;
using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Application.Common;
using Locora.Delivery.Application.Features.Couriers.Dtos;
using Locora.Delivery.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Results;

namespace Locora.Delivery.Application.Features.Couriers.Commands.UpdateCourierProfile;

public sealed record UpdateCourierProfileCommand(string Name, string PhoneNumber) : ICommand<CourierDto>;

public sealed class UpdateCourierProfileCommandValidator : AbstractValidator<UpdateCourierProfileCommand>
{
    public UpdateCourierProfileCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
    }
}

public sealed class UpdateCourierProfileCommandHandler(
    ICourierRepository couriers,
    ICurrentUser currentUser,
    IValidator<UpdateCourierProfileCommand> validator) : ICommandHandler<UpdateCourierProfileCommand, CourierDto>
{
    public async Task<Result<CourierDto>> HandleAsync(
        UpdateCourierProfileCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        Courier courier = await CourierContext.RequireOwnedCourierAsync(couriers, currentUser, cancellationToken);

        courier.UpdateProfile(command.Name, command.PhoneNumber);

        return CourierDto.FromDomain(courier);
    }
}
