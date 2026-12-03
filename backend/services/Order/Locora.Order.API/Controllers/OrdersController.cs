using Locora.Order.API.Extensions;
using Locora.Order.Application.Features.Orders.Commands.ChangeOrderStatus;
using Locora.Order.Application.Features.Orders.Commands.PlaceOrder;
using Locora.Order.Application.Features.Orders.Dtos;
using Locora.Order.Application.Features.Orders.Queries.GetMyOrders;
using Locora.Order.Application.Features.Orders.Queries.GetOrderById;
using Locora.Order.Application.Features.Orders.Queries.GetStoreOrders;
using Locora.Order.Application.Features.Orders.Queries.ListOrders;
using Locora.Order.Domain.Enums;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Locora.Order.API.Controllers;

[ApiController]
[Route("api")]
public sealed class OrdersController(IDispatcher dispatcher) : ControllerBase
{
    public sealed record PlaceOrderRequest(string DeliveryAddress, string? CustomerNotes);

    [HttpPost("orders")]
    [Authorize(Policy = AuthenticationExtensions.CustomerPolicy)]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Place(
        [FromBody] PlaceOrderRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<OrderDto> result = await dispatcher.SendAsync(
            new PlaceOrderCommand(request.DeliveryAddress, request.CustomerNotes),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("orders")]
    [Authorize(Policy = AuthenticationExtensions.AdminPolicy)]
    [ProducesResponseType(typeof(PagedResult<OrderSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAll(
        [FromQuery] OrderStatus? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        Result<PagedResult<OrderSummaryDto>> result = await dispatcher.QueryAsync(
            new ListOrdersQuery(status, search, page, pageSize),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("orders/{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        Result<OrderDto> result = await dispatcher.QueryAsync(new GetOrderByIdQuery(id), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("orders/my")]
    [Authorize(Policy = AuthenticationExtensions.CustomerPolicy)]
    [ProducesResponseType(typeof(PagedResult<OrderSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        Result<PagedResult<OrderSummaryDto>> result = await dispatcher.QueryAsync(new GetMyOrdersQuery(page, pageSize), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("stores/{storeId:guid}/orders")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(PagedResult<OrderSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByStore(
        Guid storeId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        Result<PagedResult<OrderSummaryDto>> result = await dispatcher.QueryAsync(
            new GetStoreOrdersQuery(storeId, page, pageSize),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPatch("orders/{id:guid}/confirm")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    public Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken) =>
        SendAsync(new ConfirmOrderCommand(id), cancellationToken);

    [HttpPatch("orders/{id:guid}/reject")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    public Task<IActionResult> Reject(Guid id, CancellationToken cancellationToken) =>
        SendAsync(new RejectOrderCommand(id), cancellationToken);

    [HttpPatch("orders/{id:guid}/preparing")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    public Task<IActionResult> Preparing(Guid id, CancellationToken cancellationToken) =>
        SendAsync(new MarkOrderAsPreparingCommand(id), cancellationToken);

    [HttpPatch("orders/{id:guid}/ready")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    public Task<IActionResult> Ready(Guid id, CancellationToken cancellationToken) =>
        SendAsync(new MarkOrderAsReadyCommand(id), cancellationToken);

    [HttpPatch("orders/{id:guid}/cancel")]
    [Authorize(Policy = AuthenticationExtensions.CustomerPolicy)]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    public Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken) =>
        SendAsync(new CancelOrderCommand(id), cancellationToken);

    private async Task<IActionResult> SendAsync(
        ICommand<OrderDto> command,
        CancellationToken cancellationToken)
    {
        Result<OrderDto> result = await dispatcher.SendAsync(command, cancellationToken);
        return result.ToActionResult();
    }
}
