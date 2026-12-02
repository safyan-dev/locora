using Locora.Order.Application.Abstractions;
using Locora.Order.Application.Features.Cart.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Results;
using CartEntity = Locora.Order.Domain.Entities.Cart;

namespace Locora.Order.Application.Features.Cart.Commands.ClearCart;

public sealed record ClearCartCommand : ICommand<CartDto>;

public sealed class ClearCartCommandHandler(
    ICartRepository carts,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider) : ICommandHandler<ClearCartCommand, CartDto>
{
    public async Task<Result<CartDto>> HandleAsync(
        ClearCartCommand command,
        CancellationToken cancellationToken = default)
    {
        CartEntity cart = await UpdateCartItemQuantity.UpdateCartItemQuantityCommandHandler
            .LoadOwnedCartAsync(carts, currentUser, cancellationToken);

        cart.Clear(timeProvider);

        return CartDto.FromDomain(cart);
    }
}
