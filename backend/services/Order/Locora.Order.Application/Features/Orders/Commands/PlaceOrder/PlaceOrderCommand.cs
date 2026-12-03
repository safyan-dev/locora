using FluentValidation;
using Locora.Order.Application.Abstractions;
using Locora.Order.Application.Common;
using Locora.Order.Application.Features.Orders.Dtos;
using Locora.Order.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using CartEntity = Locora.Order.Domain.Entities.Cart;
using OrderEntity = Locora.Order.Domain.Entities.Order;

namespace Locora.Order.Application.Features.Orders.Commands.PlaceOrder;

public sealed record PlaceOrderCommand(string DeliveryAddress, string? CustomerNotes)
    : ICommand<OrderDto>;

public sealed class PlaceOrderCommandValidator : AbstractValidator<PlaceOrderCommand>
{
    public PlaceOrderCommandValidator()
    {
        RuleFor(x => x.DeliveryAddress).NotEmpty().MaximumLength(300);
        RuleFor(x => x.CustomerNotes).MaximumLength(1000);
    }
}

public sealed class PlaceOrderCommandHandler(
    ICartRepository carts,
    IOrderRepository orders,
    IProductCatalog productCatalog,
    IStoreOwnershipValidator ownership,
    IDeliveryFeePolicy deliveryFees,
    IOrderNumberGenerator orderNumbers,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<PlaceOrderCommand> validator) : ICommandHandler<PlaceOrderCommand, OrderDto>
{
    public async Task<Result<OrderDto>> HandleAsync(
        PlaceOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        Guid customerId = CustomerContext.RequireCustomerId(currentUser);

        CartEntity cart = await carts.GetByCustomerIdAsync(customerId, cancellationToken)
            ?? throw new NotFoundException("cart.not_found", "There is no active cart for this customer.");

        if (cart.Items.Count == 0)
        {
            throw new DomainException("cart.empty", "An order cannot be placed from an empty cart.");
        }

        // A suspended merchant must not operate as an active merchant, so checkout re-checks
        // the store even when every cart item was added while the merchant was active.
        if (await ownership.IsSuspendedAsync(cart.StoreId, cancellationToken))
        {
            throw new DomainException(
                "merchant.suspended",
                "This store is not currently accepting orders.");
        }

        // The storefront may have closed since the items went into the cart.
        if (!await ownership.IsOpenAsync(cart.StoreId, cancellationToken))
        {
            throw new DomainException("store.closed", "This store is currently closed.");
        }

        List<(Guid ProductId, string Name, decimal UnitPrice, int Quantity)> lines = [];

        foreach (CartItem item in cart.Items)
        {
            ProductSnapshot product = await productCatalog.GetAsync(item.ProductId, cancellationToken)
                ?? throw new NotFoundException("product.not_found", $"Product {item.ProductId} is no longer available.");

            if (!product.IsAvailable)
            {
                throw new DomainException("product.unavailable", $"'{product.Name}' is currently unavailable.");
            }

            lines.Add((product.ProductId, product.Name, product.Price, item.Quantity));
        }

        var placed = OrderEntity.Place(
            customerId,
            cart.StoreId,
            orderNumbers.Next(),
            command.DeliveryAddress,
            command.CustomerNotes,
            deliveryFees.GetFee(),
            lines,
            timeProvider);

        orders.Add(placed);
        carts.Remove(cart);

        return OrderDto.FromDomain(placed);
    }
}
