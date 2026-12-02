using Locora.Delivery.Domain.Enums;
using Locora.Delivery.Domain.Events;
using Locora.SharedKernel.Domain;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;

namespace Locora.Delivery.Domain.Entities;

public sealed class Delivery : AggregateRoot
{
    private readonly List<DeliveryStatusHistory> _history = [];

    private Delivery()
    {
    }

    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public Guid? CourierId { get; private set; }

    public DeliveryStatus Status { get; private set; }

    public string PickupAddress { get; private set; } = string.Empty;

    public string DeliveryAddress { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? DeliveredAt { get; private set; }

    public bool IsReadyForPickup { get; private set; }

    public IReadOnlyCollection<DeliveryStatusHistory> History => _history.AsReadOnly();

    public static Delivery Create(
        Guid orderId,
        string pickupAddress,
        string deliveryAddress,
        IDateTimeProvider timeProvider)
    {
        if (orderId == Guid.Empty)
        {
            throw new DomainException("delivery.order_required", "A delivery must reference an order.");
        }

        if (string.IsNullOrWhiteSpace(pickupAddress) || string.IsNullOrWhiteSpace(deliveryAddress))
        {
            throw new DomainException("delivery.address_required", "Pickup and delivery addresses are required.");
        }

        DateTimeOffset now = timeProvider.UtcNow;

        Delivery delivery = new()
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            Status = DeliveryStatus.Pending,
            PickupAddress = pickupAddress.Trim(),
            DeliveryAddress = deliveryAddress.Trim(),
            CreatedAt = now,
            UpdatedAt = now,
        };

        delivery._history.Add(new DeliveryStatusHistory(delivery.Id, DeliveryStatus.Pending, "Delivery created", now));

        return delivery;
    }

    public void Assign(Courier courier, IDateTimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(courier);

        if (Status != DeliveryStatus.Pending)
        {
            throw new DomainException(
                "delivery.invalid_transition",
                $"A courier can only be assigned to a pending delivery, not a {Status} one.");
        }

        if (!courier.IsAvailable)
        {
            throw new DomainException("courier.unavailable", "The selected courier is not available.");
        }

        CourierId = courier.Id;
        courier.SetAvailability(false);
        Transition(DeliveryStatus.Assigned, $"Courier {courier.Name} assigned", timeProvider);

        Raise(new DeliveryAssignedDomainEvent(Id, OrderId, courier.Id, UpdatedAt));
    }

    public void MarkReadyForPickup(IDateTimeProvider timeProvider)
    {
        IsReadyForPickup = true;
        UpdatedAt = timeProvider.UtcNow;
    }

    public void MarkPickedUp(IDateTimeProvider timeProvider)
    {
        Transition(DeliveryStatus.PickedUp, null, timeProvider, DeliveryStatus.Assigned);
        Raise(new DeliveryPickedUpDomainEvent(Id, OrderId, UpdatedAt));
    }

    public void MarkInTransit(IDateTimeProvider timeProvider) =>
        Transition(DeliveryStatus.InTransit, null, timeProvider, DeliveryStatus.PickedUp);

    public void MarkDelivered(IDateTimeProvider timeProvider)
    {
        Transition(DeliveryStatus.Delivered, null, timeProvider, DeliveryStatus.InTransit);
        DeliveredAt = UpdatedAt;

        Raise(new DeliveryCompletedDomainEvent(Id, OrderId, UpdatedAt));
    }

    public void MarkFailed(string? notes, IDateTimeProvider timeProvider)
    {
        Transition(
            DeliveryStatus.Failed,
            notes,
            timeProvider,
            DeliveryStatus.Assigned,
            DeliveryStatus.PickedUp,
            DeliveryStatus.InTransit);

        Raise(new DeliveryFailedDomainEvent(Id, OrderId, notes, UpdatedAt));
    }

    private void Transition(
        DeliveryStatus target,
        string? notes,
        IDateTimeProvider timeProvider,
        params DeliveryStatus[] allowedFrom)
    {
        if (allowedFrom.Length > 0 && !allowedFrom.Contains(Status))
        {
            throw new DomainException(
                "delivery.invalid_transition",
                $"Cannot change delivery status from {Status} to {target}.");
        }

        Status = target;
        UpdatedAt = timeProvider.UtcNow;
        _history.Add(new DeliveryStatusHistory(Id, target, notes, UpdatedAt));
    }
}
