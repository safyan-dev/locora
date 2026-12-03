using Locora.Merchant.API.Extensions;
using Locora.Merchant.Application.Features.Stores.Commands.ChangeStoreStatus;
using Locora.Merchant.Application.Features.Stores.Commands.UpdateStore;
using Locora.Merchant.Application.Features.Stores.Dtos;
using Locora.Merchant.Application.Features.Stores.Queries.GetStoreById;
using Locora.Merchant.Application.Features.Stores.Queries.GetStores;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Locora.Merchant.API.Controllers;

[ApiController]
[Route("api/stores")]
public sealed class StoresController(IDispatcher dispatcher) : ControllerBase
{
    public sealed record UpdateStoreRequest(
        string Name,
        string Address,
        double? Latitude,
        double? Longitude,
        TimeOnly? OpeningTime,
        TimeOnly? ClosingTime);

    public sealed record ChangeStoreStatusRequest(bool IsOpen);

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<StoreDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        Result<PagedResult<StoreDto>> result = await dispatcher.QueryAsync(
            new GetStoresQuery(page, pageSize),
            cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("{id:guid}", Name = "GetStore")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(StoreDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        Result<StoreDto> result = await dispatcher.QueryAsync(new GetStoreByIdQuery(id), cancellationToken);
        return result.ToActionResult();
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(StoreDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateStoreRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<StoreDto> result = await dispatcher.SendAsync(
            new UpdateStoreCommand(
                id,
                request.Name,
                request.Address,
                request.Latitude,
                request.Longitude,
                request.OpeningTime,
                request.ClosingTime),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(StoreDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangeStatus(
        Guid id,
        [FromBody] ChangeStoreStatusRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<StoreDto> result = await dispatcher.SendAsync(
            new ChangeStoreStatusCommand(id, request.IsOpen),
            cancellationToken);

        return result.ToActionResult();
    }
}
