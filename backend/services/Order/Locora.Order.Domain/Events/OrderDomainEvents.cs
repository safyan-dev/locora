using Locora.SharedKernel.Abstractions.DomainEvents;

namespace Locora.Order.Domain.Events;

public sealed record OrderPlacedDomainEvent(
    Guid OrderId,
    Guid CustomerId,
    Guid StoreId,
    string OrderNumber,
    string DeliveryAddress,
    decimal TotalAmount,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}

public sealed record OrderConfirmedDomainEvent(
    Guid OrderId,
    Guid StoreId,
    string OrderNumber,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}

public sealed record OrderReadyDomainEvent(
    Guid OrderId,
    Guid StoreId,
    string OrderNumber,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}

public sealed record OrderCancelledDomainEvent(
    Guid OrderId,
    Guid StoreId,
    string OrderNumber,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}
