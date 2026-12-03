using Locora.BuildingBlocks.Contracts.Merchant;
using Locora.BuildingBlocks.Messaging.Outbox;
using Locora.Merchant.Domain.Events;
using Locora.SharedKernel.Abstractions.Correlation;
using Locora.SharedKernel.Abstractions.DomainEvents;

namespace Locora.Merchant.Application.Events;

internal sealed class MerchantCreatedDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<MerchantCreatedDomainEvent>
{
    public Task HandleAsync(MerchantCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new MerchantCreatedIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            MerchantId = domainEvent.MerchantId,
            OwnerId = domainEvent.OwnerId,
            Name = domainEvent.Name,
            MerchantType = domainEvent.MerchantType,
        });

        return Task.CompletedTask;
    }
}

internal sealed class MerchantStatusChangedDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<MerchantStatusChangedDomainEvent>
{
    public Task HandleAsync(MerchantStatusChangedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new MerchantStatusChangedIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            MerchantId = domainEvent.MerchantId,
            OwnerId = domainEvent.OwnerId,
            Status = domainEvent.Status,
        });

        return Task.CompletedTask;
    }
}

internal sealed class StoreCreatedDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<StoreCreatedDomainEvent>
{
    public Task HandleAsync(StoreCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new StoreCreatedIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            StoreId = domainEvent.StoreId,
            MerchantId = domainEvent.MerchantId,
            OwnerId = domainEvent.OwnerId,
            Name = domainEvent.Name,
            Address = domainEvent.Address,
            Latitude = domainEvent.Latitude,
            Longitude = domainEvent.Longitude,
        });

        return Task.CompletedTask;
    }
}

internal sealed class StoreUpdatedDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<StoreUpdatedDomainEvent>
{
    public Task HandleAsync(StoreUpdatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new StoreUpdatedIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            StoreId = domainEvent.StoreId,
            MerchantId = domainEvent.MerchantId,
            Name = domainEvent.Name,
            Address = domainEvent.Address,
            Latitude = domainEvent.Latitude,
            Longitude = domainEvent.Longitude,
        });

        return Task.CompletedTask;
    }
}

internal sealed class StoreActivatedDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<StoreActivatedDomainEvent>
{
    public Task HandleAsync(StoreActivatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new StoreActivatedIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            StoreId = domainEvent.StoreId,
            MerchantId = domainEvent.MerchantId,
            Name = domainEvent.Name,
            IsOpen = domainEvent.IsOpen,
        });

        return Task.CompletedTask;
    }
}

internal sealed class StoreClosedDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<StoreClosedDomainEvent>
{
    public Task HandleAsync(StoreClosedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new StoreClosedIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            StoreId = domainEvent.StoreId,
            MerchantId = domainEvent.MerchantId,
            Name = domainEvent.Name,
        });

        return Task.CompletedTask;
    }
}
