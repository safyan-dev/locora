using FluentValidation;
using Locora.Order.Application.Abstractions;
using Locora.Order.Application.Features.Cart.Commands.UpdateCartItemQuantity;
using Locora.Order.Application.Features.Cart.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Results;
using CartEntity = Locora.Order.Domain.Entities.Cart;

namespace Locora.Order.Application.Features.Cart.Commands.RemoveCartItem;

public sealed record RemoveCartItemCommand(Guid CartItemId) : ICommand<CartDto>;

public sealed class RemoveCartItemCommandValidator : AbstractValidator<RemoveCartItemCommand>
{
    public RemoveCartItemCommandValidator()
    {
        RuleFor(x => x.CartItemId).NotEmpty();
    }
}

public sealed class RemoveCartItemCommandHandler(
    ICartRepository carts,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<RemoveCartItemCommand> validator) : ICommandHandler<RemoveCartItemCommand, CartDto>
{
    public async Task<Result<CartDto>> HandleAsync(
        RemoveCartItemCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        CartEntity cart = await UpdateCartItemQuantityCommandHandler.LoadOwnedCartAsync(
            carts, currentUser, cancellationToken);

        cart.RemoveItem(command.CartItemId, timeProvider);

        return CartDto.FromDomain(cart);
    }
}
