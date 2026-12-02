using Locora.SharedKernel.Abstractions.DomainEvents;

namespace Locora.Delivery.Domain.Events;

public sealed record DeliveryAssignedDomainEvent(
    Guid DeliveryId,
    Guid OrderId,
    Guid CourierId,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}

public sealed record DeliveryPickedUpDomainEvent(
    Guid DeliveryId,
    Guid OrderId,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}

public sealed record DeliveryCompletedDomainEvent(
    Guid DeliveryId,
    Guid OrderId,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}

public sealed record DeliveryFailedDomainEvent(
    Guid DeliveryId,
    Guid OrderId,
    string? Reason,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}

public sealed record ProductAvailabilityChangedDomainEvent(
    Guid ProductId,
    Guid StoreId,
    bool IsAvailable,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}
