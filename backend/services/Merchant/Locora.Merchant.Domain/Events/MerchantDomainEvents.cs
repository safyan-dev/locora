using Locora.SharedKernel.Abstractions.DomainEvents;

namespace Locora.Merchant.Domain.Events;

public sealed record MerchantCreatedDomainEvent(
    Guid MerchantId,
    string OwnerId,
    string Name,
    int MerchantType,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}

/// <summary>Raised only on an actual transition, so consumers can trust it as a change feed.</summary>
public sealed record MerchantStatusChangedDomainEvent(
    Guid MerchantId,
    string OwnerId,
    int Status,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}

public sealed record StoreCreatedDomainEvent(
    Guid StoreId,
    Guid MerchantId,
    string OwnerId,
    string Name,
    string Address,
    double? Latitude,
    double? Longitude,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}

public sealed record StoreUpdatedDomainEvent(
    Guid StoreId,
    Guid MerchantId,
    string Name,
    string Address,
    double? Latitude,
    double? Longitude,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}

public sealed record StoreActivatedDomainEvent(
    Guid StoreId,
    Guid MerchantId,
    string Name,
    bool IsOpen,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}

public sealed record StoreClosedDomainEvent(
    Guid StoreId,
    Guid MerchantId,
    string Name,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}
