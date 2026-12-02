using Locora.Order.Domain.Enums;
using Locora.Order.Domain.Events;
using Locora.SharedKernel.Domain;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;

namespace Locora.Order.Domain.Entities;

public sealed class Order : AggregateRoot
{
    private readonly List<OrderItem> _items = [];

    private Order()
    {
    }

    public Guid Id { get; private set; }

    public Guid CustomerId { get; private set; }

    public Guid StoreId { get; private set; }

    public string OrderNumber { get; private set; } = string.Empty;

    public OrderStatus Status { get; private set; }

    public decimal Subtotal { get; private set; }

    public decimal DeliveryFee { get; private set; }

    public decimal TotalAmount { get; private set; }

    public string DeliveryAddress { get; private set; } = string.Empty;

    public string? CustomerNotes { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public static Order Place(
        Guid customerId,
        Guid storeId,
        string orderNumber,
        string deliveryAddress,
        string? customerNotes,
        decimal deliveryFee,
        IEnumerable<(Guid ProductId, string Name, decimal UnitPrice, int Quantity)> lines,
        IDateTimeProvider timeProvider)
    {
        if (customerId == Guid.Empty)
        {
            throw new DomainException("order.customer_required", "An order must belong to a customer.");
        }

        if (storeId == Guid.Empty)
        {
            throw new DomainException("order.store_required", "An order must belong to a store.");
        }

        if (string.IsNullOrWhiteSpace(deliveryAddress))
        {
            throw new DomainException("order.address_required", "A delivery address is required.");
        }

        if (deliveryFee < 0)
        {
            throw new DomainException("order.delivery_fee_invalid", "Delivery fee cannot be negative.");
        }

        List<(Guid ProductId, string Name, decimal UnitPrice, int Quantity)> itemLines = [.. lines];

        if (itemLines.Count == 0)
        {
            throw new DomainException("order.items_required", "An order must contain at least one item.");
        }

        DateTimeOffset now = timeProvider.UtcNow;

        Order order = new()
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            StoreId = storeId,
            OrderNumber = orderNumber,
            Status = OrderStatus.Pending,
            DeliveryAddress = deliveryAddress.Trim(),
            CustomerNotes = string.IsNullOrWhiteSpace(customerNotes) ? null : customerNotes.Trim(),
            DeliveryFee = decimal.Round(deliveryFee, 2, MidpointRounding.AwayFromZero),
            CreatedAt = now,
            UpdatedAt = now,
        };

        foreach ((Guid productId, string name, decimal unitPrice, int quantity) in itemLines)
        {
            order._items.Add(new OrderItem(Guid.NewGuid(), productId, name, unitPrice, quantity));
        }

        order.Recalculate();

        order.Raise(new OrderPlacedDomainEvent(
            order.Id,
            order.CustomerId,
            order.StoreId,
            order.OrderNumber,
            order.DeliveryAddress,
            order.TotalAmount,
            now));

        return order;
    }

    public void Confirm(IDateTimeProvider timeProvider)
    {
        Transition(OrderStatus.Confirmed, [OrderStatus.Pending], timeProvider);
        Raise(new OrderConfirmedDomainEvent(Id, StoreId, OrderNumber, UpdatedAt));
    }

    public void Reject(IDateTimeProvider timeProvider) =>
        Transition(OrderStatus.Rejected, [OrderStatus.Pending], timeProvider);

    public void MarkPreparing(IDateTimeProvider timeProvider) =>
        Transition(OrderStatus.Preparing, [OrderStatus.Confirmed], timeProvider);

    public void MarkReady(IDateTimeProvider timeProvider)
    {
        Transition(OrderStatus.Ready, [OrderStatus.Preparing], timeProvider);
        Raise(new OrderReadyDomainEvent(Id, StoreId, OrderNumber, UpdatedAt));
    }

    public void Cancel(IDateTimeProvider timeProvider)
    {
        Transition(OrderStatus.Cancelled, [OrderStatus.Pending, OrderStatus.Confirmed], timeProvider);
        Raise(new OrderCancelledDomainEvent(Id, StoreId, OrderNumber, UpdatedAt));
    }

    public void EnsureOwnedBy(Guid customerId)
    {
        if (CustomerId != customerId)
        {
            throw new ForbiddenException("Only the customer who placed this order can access it.");
        }
    }

    private void Transition(OrderStatus target, OrderStatus[] allowedFrom, IDateTimeProvider timeProvider)
    {
        if (!allowedFrom.Contains(Status))
        {
            throw new DomainException(
                "order.invalid_transition",
                $"Cannot change order status from {Status} to {target}.");
        }

        Status = target;
        UpdatedAt = timeProvider.UtcNow;
    }

    private void Recalculate()
    {
        Subtotal = decimal.Round(_items.Sum(item => item.LineTotal), 2, MidpointRounding.AwayFromZero);
        TotalAmount = decimal.Round(Subtotal + DeliveryFee, 2, MidpointRounding.AwayFromZero);
    }
}
