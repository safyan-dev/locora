using Locora.Delivery.Domain.Enums;

namespace Locora.Delivery.Domain.Entities;

public sealed class DeliveryStatusHistory
{
    private DeliveryStatusHistory()
    {
    }

    internal DeliveryStatusHistory(Guid deliveryId, DeliveryStatus status, string? notes, DateTimeOffset createdAt)
    {
        DeliveryId = deliveryId;
        Status = status;
        Notes = notes;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid DeliveryId { get; private set; }

    public DeliveryStatus Status { get; private set; }

    public string? Notes { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
