using Locora.SharedKernel.Exceptions;

namespace Locora.Order.Domain.Entities;

public sealed class CartItem
{
    private CartItem()
    {
    }

    internal CartItem(Guid id, Guid productId, string productName, decimal unitPrice, int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("cart.quantity_invalid", "Quantity must be greater than zero.");
        }

        Id = id;
        ProductId = productId;
        ProductName = productName;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    public Guid Id { get; private set; }

    public Guid CartId { get; private set; }

    public Guid ProductId { get; private set; }

    public string ProductName { get; private set; } = string.Empty;

    public decimal UnitPrice { get; private set; }

    public int Quantity { get; private set; }

    internal void ChangeQuantity(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("cart.quantity_invalid", "Quantity must be greater than zero.");
        }

        Quantity = quantity;
    }
}
