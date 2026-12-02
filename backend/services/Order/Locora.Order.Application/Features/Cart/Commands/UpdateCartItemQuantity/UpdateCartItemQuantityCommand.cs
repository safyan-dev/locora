using FluentValidation;
using Locora.Order.Application.Abstractions;
using Locora.Order.Application.Features.Cart.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using CartEntity = Locora.Order.Domain.Entities.Cart;

namespace Locora.Order.Application.Features.Cart.Commands.UpdateCartItemQuantity;

public sealed record UpdateCartItemQuantityCommand(Guid CartItemId, int Quantity) : ICommand<CartDto>;

public sealed class UpdateCartItemQuantityCommandValidator : AbstractValidator<UpdateCartItemQuantityCommand>
{
    public UpdateCartItemQuantityCommandValidator()
    {
        RuleFor(x => x.CartItemId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0).WithMessage("Quantity must be greater than zero.");
    }
}

public sealed class UpdateCartItemQuantityCommandHandler(
    ICartRepository carts,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<UpdateCartItemQuantityCommand> validator) : ICommandHandler<UpdateCartItemQuantityCommand, CartDto>
{
    public async Task<Result<CartDto>> HandleAsync(
        UpdateCartItemQuantityCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        CartEntity cart = await LoadOwnedCartAsync(carts, currentUser, cancellationToken);

        cart.ChangeItemQuantity(command.CartItemId, command.Quantity, timeProvider);

        return CartDto.FromDomain(cart);
    }

    internal static async Task<CartEntity> LoadOwnedCartAsync(
        ICartRepository carts,
        ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        string userId = currentUser.UserId
            ?? throw new ForbiddenException("An authenticated customer is required.");

        if (!Guid.TryParse(userId, out Guid customerId))
        {
            throw new ForbiddenException("The current user identifier is not a valid customer id.");
        }

        CartEntity cart = await carts.GetByCustomerIdAsync(customerId, cancellationToken)
            ?? throw new NotFoundException("cart.not_found", "There is no active cart for this customer.");

        cart.EnsureOwnedBy(customerId);

        return cart;
    }
}
