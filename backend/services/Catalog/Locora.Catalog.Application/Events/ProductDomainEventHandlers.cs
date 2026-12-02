using Locora.BuildingBlocks.Contracts.Catalog;
using Locora.BuildingBlocks.Messaging.Outbox;
using Locora.Catalog.Domain.Events;
using Locora.SharedKernel.Abstractions.Correlation;
using Locora.SharedKernel.Abstractions.DomainEvents;

namespace Locora.Catalog.Application.Events;

internal sealed class ProductCreatedDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<ProductCreatedDomainEvent>
{
    public Task HandleAsync(ProductCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new ProductCreatedIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            ProductId = domainEvent.ProductId,
            StoreId = domainEvent.StoreId,
            CategoryId = domainEvent.CategoryId,
            Name = domainEvent.Name,
        });

        return Task.CompletedTask;
    }
}

internal sealed class CatalogProductAvailabilityChangedDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<CatalogProductAvailabilityChangedDomainEvent>
{
    public Task HandleAsync(
        CatalogProductAvailabilityChangedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new ProductAvailabilityChangedIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            ProductId = domainEvent.ProductId,
            StoreId = domainEvent.StoreId,
            IsAvailable = domainEvent.IsAvailable,
        });

        return Task.CompletedTask;
    }
}
