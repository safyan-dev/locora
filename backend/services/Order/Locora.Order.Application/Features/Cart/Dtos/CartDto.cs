using CartEntity = Locora.Order.Domain.Entities.Cart;

namespace Locora.Order.Application.Features.Cart.Dtos;

public sealed record CartItemDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity);

public sealed record CartDto(
    Guid Id,
    Guid CustomerId,
    Guid StoreId,
    IReadOnlyList<CartItemDto> Items,
    decimal Subtotal)
{
    public static CartDto FromDomain(CartEntity cart)
    {
        ArgumentNullException.ThrowIfNull(cart);

        IReadOnlyList<CartItemDto> items = [.. cart.Items
            .Select(item => new CartItemDto(
                item.Id,
                item.ProductId,
                item.ProductName,
                item.UnitPrice,
                item.Quantity))];

        decimal subtotal = decimal.Round(
            items.Sum(item => item.UnitPrice * item.Quantity),
            2,
            MidpointRounding.AwayFromZero);

        return new CartDto(cart.Id, cart.CustomerId, cart.StoreId, items, subtotal);
    }
}
