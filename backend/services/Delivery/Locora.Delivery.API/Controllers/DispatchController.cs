using Locora.Delivery.API.Extensions;
using Locora.Delivery.Application.Features.Couriers.Dtos;
using Locora.Delivery.Application.Features.Couriers.Queries.ListCouriers;
using Locora.Delivery.Application.Features.Deliveries.Dtos;
using Locora.Delivery.Application.Features.Deliveries.Queries.ListDeliveries;
using Locora.Delivery.Domain.Enums;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Locora.Delivery.API.Controllers;

/// <summary>Dispatch surface for admins: platform-wide lookups that couriers do not need.</summary>
[ApiController]
[Route("api")]
public sealed class DispatchController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet("couriers")]
    [Authorize(Policy = AuthenticationExtensions.AdminPolicy)]
    [ProducesResponseType(typeof(IReadOnlyList<CourierDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListCouriers(CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<CourierDto>> result = await dispatcher.QueryAsync(
            new ListCouriersQuery(),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("deliveries")]
    [Authorize(Policy = AuthenticationExtensions.AdminPolicy)]
    [ProducesResponseType(typeof(PagedResult<DeliveryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListDeliveries(
        [FromQuery] DeliveryStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        Result<PagedResult<DeliveryDto>> result = await dispatcher.QueryAsync(
            new ListDeliveriesQuery(status, page, pageSize),
            cancellationToken);

        return result.ToActionResult();
    }
}
