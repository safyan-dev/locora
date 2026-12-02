using Locora.SharedKernel.Exceptions;

namespace Locora.Order.Domain.Entities;

/// <summary>
/// A line on a placed order. Name and price are snapshots taken at checkout so the order
/// remains a faithful historical record even if the catalog changes later.
/// </summary>
public sealed class OrderItem
{
    private OrderItem()
    {
    }

    internal OrderItem(Guid id, Guid productId, string productName, decimal unitPrice, int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("order.item_quantity_invalid", "Item quantity must be greater than zero.");
        }

        if (unitPrice <= 0)
        {
            throw new DomainException("order.item_price_invalid", "Item unit price must be greater than zero.");
        }

        Id = id;
        ProductId = productId;
        ProductName = productName;
        UnitPrice = unitPrice;
        Quantity = quantity;
        LineTotal = decimal.Round(unitPrice * quantity, 2, MidpointRounding.AwayFromZero);
    }

    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public Guid ProductId { get; private set; }

    public string ProductName { get; private set; } = string.Empty;

    public decimal UnitPrice { get; private set; }

    public int Quantity { get; private set; }

    public decimal LineTotal { get; private set; }
}
