using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Application.Common;
using Locora.Delivery.Application.Features.Couriers.Dtos;
using Locora.Delivery.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Results;

namespace Locora.Delivery.Application.Features.Couriers.Commands.UpdateCourierAvailability;

public sealed record UpdateCourierAvailabilityCommand(bool IsAvailable) : ICommand<CourierDto>;

public sealed class UpdateCourierAvailabilityCommandHandler(
    ICourierRepository couriers,
    ICurrentUser currentUser) : ICommandHandler<UpdateCourierAvailabilityCommand, CourierDto>
{
    public async Task<Result<CourierDto>> HandleAsync(
        UpdateCourierAvailabilityCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        Courier courier = await CourierContext.RequireOwnedCourierAsync(couriers, currentUser, cancellationToken);
        courier.SetAvailability(command.IsAvailable);

        return CourierDto.FromDomain(courier);
    }
}
