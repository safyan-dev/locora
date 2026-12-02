using Locora.SharedKernel.Abstractions.DomainEvents;

namespace Locora.Catalog.Domain.Events;

public sealed record ProductCreatedDomainEvent(
    Guid ProductId,
    Guid StoreId,
    Guid CategoryId,
    string Name,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}

public sealed record CatalogProductAvailabilityChangedDomainEvent(
    Guid ProductId,
    Guid StoreId,
    bool IsAvailable,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}
