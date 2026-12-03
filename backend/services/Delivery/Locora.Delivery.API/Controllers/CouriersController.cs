using Locora.Delivery.API.Extensions;
using Locora.Delivery.Application.Features.Couriers.Commands.RegisterCourier;
using Locora.Delivery.Application.Features.Couriers.Commands.UpdateCourierAvailability;
using Locora.Delivery.Application.Features.Couriers.Commands.UpdateCourierProfile;
using Locora.Delivery.Application.Features.Couriers.Dtos;
using Locora.Delivery.Application.Features.Couriers.Queries.GetMyCourier;
using Locora.Delivery.Application.Features.Deliveries.Dtos;
using Locora.Delivery.Application.Features.Deliveries.Queries.GetDelivery;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Locora.Delivery.API.Controllers;

[ApiController]
[Route("api/couriers")]
[Authorize(Policy = AuthenticationExtensions.CourierPolicy)]
public sealed class CouriersController(IDispatcher dispatcher) : ControllerBase
{
    public sealed record RegisterCourierRequest(string Name, string PhoneNumber);

    public sealed record UpdateCourierProfileRequest(string Name, string PhoneNumber);

    public sealed record UpdateAvailabilityRequest(bool IsAvailable);

    [HttpPost]
    [ProducesResponseType(typeof(CourierDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterCourierRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<CourierDto> result = await dispatcher.SendAsync(
            new RegisterCourierCommand(request.Name, request.PhoneNumber),
            cancellationToken);

        return result.ToActionResult();
    }

    /// <summary>The signed-in courier's profile. A 404 means the account is not a courier yet.</summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(CourierDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> MyProfile(CancellationToken cancellationToken)
    {
        Result<CourierDto> result = await dispatcher.QueryAsync(new GetMyCourierQuery(), cancellationToken);
        return result.ToActionResult();
    }

    [HttpPut("me")]
    [ProducesResponseType(typeof(CourierDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateProfile(
        [FromBody] UpdateCourierProfileRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<CourierDto> result = await dispatcher.SendAsync(
            new UpdateCourierProfileCommand(request.Name, request.PhoneNumber),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPatch("me/availability")]
    [ProducesResponseType(typeof(CourierDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateAvailability(
        [FromBody] UpdateAvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<CourierDto> result = await dispatcher.SendAsync(
            new UpdateCourierAvailabilityCommand(request.IsAvailable),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("me/deliveries")]
    [ProducesResponseType(typeof(IReadOnlyList<DeliveryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MyDeliveries(CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<DeliveryDto>> result = await dispatcher.QueryAsync(new GetCourierDeliveriesQuery(), cancellationToken);
        return result.ToActionResult();
    }
}
