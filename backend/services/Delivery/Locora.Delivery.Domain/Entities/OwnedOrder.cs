namespace Locora.Delivery.Domain.Entities;

/// <summary>
/// Local projection of an order's customer, kept current from order service events so delivery
/// reads can be scoped to the customer who placed the order without a synchronous order call.
/// </summary>
public sealed class OwnedOrder
{
    public OwnedOrder(Guid orderId, Guid customerId)
    {
        OrderId = orderId;
        CustomerId = customerId;
    }

    public Guid OrderId { get; private set; }

    public Guid CustomerId { get; private set; }
}
