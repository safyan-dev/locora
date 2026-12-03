using Locora.Delivery.API.Extensions;
using Locora.Delivery.Application.Features.Deliveries.Commands.ChangeDeliveryStatus;
using Locora.Delivery.Application.Features.Deliveries.Commands.CreateDelivery;
using Locora.Delivery.Application.Features.Deliveries.Dtos;
using Locora.Delivery.Application.Features.Deliveries.Queries.GetDelivery;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Locora.Delivery.API.Controllers;

[ApiController]
[Route("api")]
public sealed class DeliveriesController(IDispatcher dispatcher) : ControllerBase
{
    public sealed record CreateDeliveryRequest(Guid OrderId, string PickupAddress, string DeliveryAddress);

    public sealed record AssignCourierRequest(Guid CourierId);

    public sealed record FailDeliveryRequest(string? Notes);

    /// <summary>Manual dispatch entry: automatic creation happens from order events. Admins only.</summary>
    [HttpPost("deliveries")]
    [Authorize(Policy = AuthenticationExtensions.AdminPolicy)]
    [ProducesResponseType(typeof(DeliveryDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        [FromBody] CreateDeliveryRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<DeliveryDto> result = await dispatcher.SendAsync(
            new CreateDeliveryCommand(request.OrderId, request.PickupAddress, request.DeliveryAddress),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("deliveries/{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(DeliveryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        Result<DeliveryDto> result = await dispatcher.QueryAsync(new GetDeliveryByIdQuery(id), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("orders/{orderId:guid}/delivery")]
    [Authorize]
    [ProducesResponseType(typeof(DeliveryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByOrderId(Guid orderId, CancellationToken cancellationToken)
    {
        Result<DeliveryDto> result = await dispatcher.QueryAsync(new GetDeliveryByOrderIdQuery(orderId), cancellationToken);
        return result.ToActionResult();
    }

    [HttpPost("deliveries/{id:guid}/assign")]
    [Authorize(Policy = AuthenticationExtensions.AdminPolicy)]
    [ProducesResponseType(typeof(DeliveryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Assign(
        Guid id,
        [FromBody] AssignCourierRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<DeliveryDto> result = await dispatcher.SendAsync(
            new AssignCourierCommand(id, request.CourierId),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPatch("deliveries/{id:guid}/pickup")]
    [Authorize(Policy = AuthenticationExtensions.CourierPolicy)]
    [ProducesResponseType(typeof(DeliveryDto), StatusCodes.Status200OK)]
    public Task<IActionResult> PickUp(Guid id, CancellationToken cancellationToken) =>
        SendAsync(new MarkDeliveryAsPickedUpCommand(id), cancellationToken);

    [HttpPatch("deliveries/{id:guid}/in-transit")]
    [Authorize(Policy = AuthenticationExtensions.CourierPolicy)]
    [ProducesResponseType(typeof(DeliveryDto), StatusCodes.Status200OK)]
    public Task<IActionResult> InTransit(Guid id, CancellationToken cancellationToken) =>
        SendAsync(new MarkDeliveryAsInTransitCommand(id), cancellationToken);

    [HttpPatch("deliveries/{id:guid}/delivered")]
    [Authorize(Policy = AuthenticationExtensions.CourierPolicy)]
    [ProducesResponseType(typeof(DeliveryDto), StatusCodes.Status200OK)]
    public Task<IActionResult> Delivered(Guid id, CancellationToken cancellationToken) =>
        SendAsync(new MarkDeliveryAsDeliveredCommand(id), cancellationToken);

    [HttpPatch("deliveries/{id:guid}/failed")]
    [Authorize(Policy = AuthenticationExtensions.CourierPolicy)]
    [ProducesResponseType(typeof(DeliveryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Failed(
        Guid id,
        [FromBody] FailDeliveryRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<DeliveryDto> result = await dispatcher.SendAsync(
            new MarkDeliveryAsFailedCommand(id, request.Notes),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("deliveries/{id:guid}/history")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<DeliveryStatusHistoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> History(Guid id, CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<DeliveryStatusHistoryDto>> result = await dispatcher.QueryAsync(new GetDeliveryHistoryQuery(id), cancellationToken);
        return result.ToActionResult();
    }

    private async Task<IActionResult> SendAsync(
        ICommand<DeliveryDto> command,
        CancellationToken cancellationToken)
    {
        Result<DeliveryDto> result = await dispatcher.SendAsync(command, cancellationToken);
        return result.ToActionResult();
    }
}
