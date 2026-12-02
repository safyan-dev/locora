using Locora.Order.API.Extensions;
using Locora.Order.Application.Features.Cart.Commands.AddToCart;
using Locora.Order.Application.Features.Cart.Commands.ClearCart;
using Locora.Order.Application.Features.Cart.Commands.RemoveCartItem;
using Locora.Order.Application.Features.Cart.Commands.UpdateCartItemQuantity;
using Locora.Order.Application.Features.Cart.Dtos;
using Locora.Order.Application.Features.Cart.Queries.GetMyCart;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Locora.Order.API.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize(Policy = AuthenticationExtensions.CustomerPolicy)]
public sealed class CartController(IDispatcher dispatcher) : ControllerBase
{
    public sealed record AddItemRequest(Guid ProductId, int Quantity);

    public sealed record UpdateQuantityRequest(int Quantity);

    [HttpGet]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        Result<CartDto?> result = await dispatcher.QueryAsync(new GetMyCartQuery(), cancellationToken);
        return result.IsSuccess && result.Value is null ? NoContent() : result.ToActionResult();
    }

    [HttpPost("items")]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> AddItem(
        [FromBody] AddItemRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<CartDto> result = await dispatcher.SendAsync(
            new AddToCartCommand(request.ProductId, request.Quantity),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPatch("items/{id:guid}")]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateQuantity(
        Guid id,
        [FromBody] UpdateQuantityRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<CartDto> result = await dispatcher.SendAsync(
            new UpdateCartItemQuantityCommand(id, request.Quantity),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete("items/{id:guid}")]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveItem(Guid id, CancellationToken cancellationToken)
    {
        Result<CartDto> result = await dispatcher.SendAsync(new RemoveCartItemCommand(id), cancellationToken);
        return result.ToActionResult();
    }

    [HttpDelete]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Clear(CancellationToken cancellationToken)
    {
        Result<CartDto> result = await dispatcher.SendAsync(new ClearCartCommand(), cancellationToken);
        return result.ToActionResult();
    }
}
