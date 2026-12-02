using Locora.Order.Application.Abstractions;
using Locora.Order.Application.Features.Cart.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using CartEntity = Locora.Order.Domain.Entities.Cart;

namespace Locora.Order.Application.Features.Cart.Queries.GetMyCart;

public sealed record GetMyCartQuery : IQuery<CartDto?>;

public sealed class GetMyCartQueryHandler(ICartRepository carts, ICurrentUser currentUser)
    : IQueryHandler<GetMyCartQuery, CartDto?>
{
    public async Task<Result<CartDto?>> HandleAsync(
        GetMyCartQuery query,
        CancellationToken cancellationToken = default)
    {
        string userId = currentUser.UserId
            ?? throw new ForbiddenException("An authenticated customer is required.");

        if (!Guid.TryParse(userId, out Guid customerId))
        {
            throw new ForbiddenException("The current user identifier is not a valid customer id.");
        }

        CartEntity? cart = await carts.GetByCustomerIdAsync(customerId, cancellationToken);

        return Result.Success(cart is null ? null : CartDto.FromDomain(cart));
    }
}
