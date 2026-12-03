using FluentValidation;
using Locora.Order.Application.Abstractions;
using Locora.Order.Application.Features.Cart.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using CartEntity = Locora.Order.Domain.Entities.Cart;

namespace Locora.Order.Application.Features.Cart.Commands.AddToCart;

public sealed record AddToCartCommand(Guid ProductId, int Quantity) : ICommand<CartDto>;

public sealed class AddToCartCommandValidator : AbstractValidator<AddToCartCommand>
{
    public AddToCartCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0).WithMessage("Quantity must be greater than zero.");
    }
}

public sealed class AddToCartCommandHandler(
    ICartRepository carts,
    IProductCatalog productCatalog,
    IStoreOwnershipValidator ownership,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<AddToCartCommand> validator) : ICommandHandler<AddToCartCommand, CartDto>
{
    public async Task<Result<CartDto>> HandleAsync(
        AddToCartCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        Guid customerId = GetCustomerId(currentUser);

        ProductSnapshot product = await productCatalog.GetAsync(command.ProductId, cancellationToken)
            ?? throw new NotFoundException("product.not_found", "The product could not be found.");

        if (!product.IsAvailable)
        {
            throw new DomainException("product.unavailable", "This product is currently unavailable.");
        }

        // A suspended merchant must not operate as an active merchant, so customers cannot
        // start or extend a cart with its products.
        if (await ownership.IsSuspendedAsync(product.StoreId, cancellationToken))
        {
            throw new DomainException(
                "merchant.suspended",
                "This store is not currently accepting orders.");
        }

        // A closed storefront cannot take new business either.
        if (!await ownership.IsOpenAsync(product.StoreId, cancellationToken))
        {
            throw new DomainException("store.closed", "This store is currently closed.");
        }

        CartEntity? cart = await carts.GetByCustomerIdAsync(customerId, cancellationToken);

        // Capture what was already persisted before the mutation; anything else is a new row.
        HashSet<Guid> existingItemIds = cart is null
            ? []
            : [.. cart.Items.Select(item => item.Id)];

        if (cart is null)
        {
            cart = CartEntity.Create(customerId, product.StoreId, timeProvider);
            carts.Add(cart);
        }

        cart.AddItem(
            product.ProductId,
            product.Name,
            product.Price,
            command.Quantity,
            product.StoreId,
            timeProvider);

        // The cart is tracked, so the item just appended needs to be registered as new.
        carts.TrackNewItems(cart, existingItemIds);

        return CartDto.FromDomain(cart);
    }

    private static Guid GetCustomerId(ICurrentUser currentUser)
    {
        string userId = currentUser.UserId
            ?? throw new ForbiddenException("An authenticated customer is required.");

        return Guid.TryParse(userId, out Guid parsed)
            ? parsed
            : throw new ForbiddenException("The current user identifier is not a valid customer id.");
    }
}
