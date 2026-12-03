using FluentValidation;
using Locora.Order.Application.Abstractions;
using Locora.Order.Application.Common;
using Locora.Order.Application.Features.Orders.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using OrderEntity = Locora.Order.Domain.Entities.Order;

namespace Locora.Order.Application.Features.Orders.Commands.ChangeOrderStatus;

public sealed record ConfirmOrderCommand(Guid OrderId) : ICommand<OrderDto>;

public sealed record RejectOrderCommand(Guid OrderId) : ICommand<OrderDto>;

public sealed record MarkOrderAsPreparingCommand(Guid OrderId) : ICommand<OrderDto>;

public sealed record MarkOrderAsReadyCommand(Guid OrderId) : ICommand<OrderDto>;

public sealed record CancelOrderCommand(Guid OrderId) : ICommand<OrderDto>;

internal static class MerchantOrderAccess
{
    internal static async Task<OrderEntity> RequireMerchantOwnedOrderAsync(
        IOrderRepository orders,
        IStoreOwnershipValidator ownership,
        ICurrentUser currentUser,
        Guid orderId,
        CancellationToken cancellationToken)
    {
        OrderEntity order = await orders.GetByIdWithItemsAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("order.not_found", "Order was not found.");

        string userId = currentUser.UserId
            ?? throw new ForbiddenException("An authenticated merchant is required.");

        // A suspended merchant must not operate as an active merchant, so its fulfilment
        // flow (confirm/reject/preparing/ready) is frozen.
        return !await ownership.IsOwnedByAsync(order.StoreId, userId, cancellationToken)
            ? throw new ForbiddenException("You do not manage the store this order belongs to.")
            : await ownership.IsSuspendedAsync(order.StoreId, cancellationToken)
                ? throw new DomainException(
                    "merchant.suspended",
                    "A suspended merchant cannot manage orders.")
                : order;
    }
}

public sealed class ConfirmOrderCommandHandler(
    IOrderRepository orders,
    IStoreOwnershipValidator ownership,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider) : ICommandHandler<ConfirmOrderCommand, OrderDto>
{
    public async Task<Result<OrderDto>> HandleAsync(
        ConfirmOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        OrderEntity order = await MerchantOrderAccess.RequireMerchantOwnedOrderAsync(
            orders, ownership, currentUser, command.OrderId, cancellationToken);

        order.Confirm(timeProvider);

        return OrderDto.FromDomain(order);
    }
}

public sealed class RejectOrderCommandHandler(
    IOrderRepository orders,
    IStoreOwnershipValidator ownership,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider) : ICommandHandler<RejectOrderCommand, OrderDto>
{
    public async Task<Result<OrderDto>> HandleAsync(
        RejectOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        OrderEntity order = await MerchantOrderAccess.RequireMerchantOwnedOrderAsync(
            orders, ownership, currentUser, command.OrderId, cancellationToken);

        order.Reject(timeProvider);

        return OrderDto.FromDomain(order);
    }
}

public sealed class MarkOrderAsPreparingCommandHandler(
    IOrderRepository orders,
    IStoreOwnershipValidator ownership,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider) : ICommandHandler<MarkOrderAsPreparingCommand, OrderDto>
{
    public async Task<Result<OrderDto>> HandleAsync(
        MarkOrderAsPreparingCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        OrderEntity order = await MerchantOrderAccess.RequireMerchantOwnedOrderAsync(
            orders, ownership, currentUser, command.OrderId, cancellationToken);

        order.MarkPreparing(timeProvider);

        return OrderDto.FromDomain(order);
    }
}

public sealed class MarkOrderAsReadyCommandHandler(
    IOrderRepository orders,
    IStoreOwnershipValidator ownership,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider) : ICommandHandler<MarkOrderAsReadyCommand, OrderDto>
{
    public async Task<Result<OrderDto>> HandleAsync(
        MarkOrderAsReadyCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        OrderEntity order = await MerchantOrderAccess.RequireMerchantOwnedOrderAsync(
            orders, ownership, currentUser, command.OrderId, cancellationToken);

        order.MarkReady(timeProvider);

        return OrderDto.FromDomain(order);
    }
}

public sealed class CancelOrderCommandHandler(
    IOrderRepository orders,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<CancelOrderCommand> validator) : ICommandHandler<CancelOrderCommand, OrderDto>
{
    public async Task<Result<OrderDto>> HandleAsync(
        CancelOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        OrderEntity order = await orders.GetByIdWithItemsAsync(command.OrderId, cancellationToken)
            ?? throw new NotFoundException("order.not_found", "Order was not found.");

        order.EnsureOwnedBy(CustomerContext.RequireCustomerId(currentUser));

        order.Cancel(timeProvider);

        return OrderDto.FromDomain(order);
    }
}

public sealed class CancelOrderCommandValidator : AbstractValidator<CancelOrderCommand>
{
    public CancelOrderCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
    }
}
