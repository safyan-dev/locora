using Locora.Merchant.API.Extensions;
using Locora.Merchant.Application.Features.Merchants.Commands.ChangeMerchantStatus;
using Locora.Merchant.Application.Features.Merchants.Commands.CreateMerchant;
using Locora.Merchant.Application.Features.Merchants.Commands.UpdateMerchant;
using Locora.Merchant.Application.Features.Merchants.Dtos;
using Locora.Merchant.Application.Features.Merchants.Queries.GetMerchantById;
using Locora.Merchant.Application.Features.Merchants.Queries.GetMerchants;
using Locora.Merchant.Application.Features.Merchants.Queries.GetMyMerchant;
using Locora.Merchant.Application.Features.Stores.Commands.CreateStore;
using Locora.Merchant.Application.Features.Stores.Dtos;
using Locora.Merchant.Application.Features.Stores.Queries.GetStoresByMerchant;
using Locora.Merchant.Domain.Enums;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Locora.Merchant.API.Controllers;

[ApiController]
[Route("api/merchants")]
public sealed class MerchantsController(IDispatcher dispatcher) : ControllerBase
{
    public sealed record CreateMerchantRequest(
        string Name,
        string Description,
        MerchantType MerchantType,
        string Email,
        string PhoneNumber,
        string? ImageUrl);

    public sealed record UpdateMerchantRequest(
        string Name,
        string Description,
        MerchantType MerchantType,
        string Email,
        string PhoneNumber,
        string? ImageUrl);

    [HttpPost]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(MerchantDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        [FromBody] CreateMerchantRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<MerchantDto> result = await dispatcher.SendAsync(
            new CreateMerchantCommand(
                request.Name,
                request.Description,
                request.MerchantType,
                request.Email,
                request.PhoneNumber,
                request.ImageUrl),
            cancellationToken);

        return result.IsFailure ? result.ToActionResult() : CreatedAtRoute("GetMerchant", new { id = result.Value.Id }, result.Value);
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<MerchantDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] MerchantStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        // Non-admins are forced to Active inside the query; admins may filter any status.
        Result<PagedResult<MerchantDto>> result = await dispatcher.QueryAsync(
            new GetMerchantsQuery(status, page, pageSize),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("me")]
    [Authorize(Policy = AuthenticationExtensions.MerchantPolicy)]
    [ProducesResponseType(typeof(MerchantDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        Result<MerchantDto> result = await dispatcher.QueryAsync(new GetMyMerchantQuery(), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("{id:guid}", Name = "GetMerchant")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MerchantDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        Result<MerchantDto> result = await dispatcher.QueryAsync(new GetMerchantByIdQuery(id), cancellationToken);
        return result.ToActionResult();
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(MerchantDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateMerchantRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<MerchantDto> result = await dispatcher.SendAsync(
            new UpdateMerchantCommand(
                id,
                request.Name,
                request.Description,
                request.MerchantType,
                request.Email,
                request.PhoneNumber,
                request.ImageUrl),
            cancellationToken);

        return result.ToActionResult();
    }

    public sealed record ChangeMerchantStatusRequest(MerchantStatus Status);

    /// <summary>Platform review: activate a Pending merchant or suspend it. Admins only.</summary>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = AuthenticationExtensions.AdminPolicy)]
    [ProducesResponseType(typeof(MerchantDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangeStatus(
        Guid id,
        [FromBody] ChangeMerchantStatusRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<MerchantDto> result = await dispatcher.SendAsync(
            new ChangeMerchantStatusCommand(id, request.Status),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("{id:guid}/stores")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(StoreDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateStore(
        Guid id,
        [FromBody] CreateStoreRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<StoreDto> result = await dispatcher.SendAsync(
            new CreateStoreCommand(
                id,
                request.Name,
                request.Address,
                request.Latitude,
                request.Longitude,
                request.OpeningTime,
                request.ClosingTime),
            cancellationToken);

        return result.IsFailure
            ? result.ToActionResult()
            : CreatedAtRoute(
            "GetStore",
            new { id = result.Value.Id },
            result.Value);
    }

    [HttpGet("{id:guid}/stores")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<StoreDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListStores(Guid id, CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<StoreDto>> result = await dispatcher.QueryAsync(new GetStoresByMerchantQuery(id), cancellationToken);
        return result.ToActionResult();
    }
}

public sealed record CreateStoreRequest(
    string Name,
    string Address,
    double? Latitude,
    double? Longitude,
    TimeOnly? OpeningTime,
    TimeOnly? ClosingTime);
