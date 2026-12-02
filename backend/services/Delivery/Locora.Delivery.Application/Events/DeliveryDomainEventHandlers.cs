using Locora.BuildingBlocks.Contracts.Delivery;
using Locora.BuildingBlocks.Messaging.Outbox;
using Locora.Delivery.Domain.Events;
using Locora.SharedKernel.Abstractions.Correlation;
using Locora.SharedKernel.Abstractions.DomainEvents;

namespace Locora.Delivery.Application.Events;

internal sealed class DeliveryAssignedDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<DeliveryAssignedDomainEvent>
{
    public Task HandleAsync(DeliveryAssignedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new DeliveryAssignedIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            DeliveryId = domainEvent.DeliveryId,
            OrderId = domainEvent.OrderId,
            CourierId = domainEvent.CourierId,
        });

        return Task.CompletedTask;
    }
}

internal sealed class DeliveryPickedUpDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<DeliveryPickedUpDomainEvent>
{
    public Task HandleAsync(DeliveryPickedUpDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new DeliveryPickedUpIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            DeliveryId = domainEvent.DeliveryId,
            OrderId = domainEvent.OrderId,
        });

        return Task.CompletedTask;
    }
}

internal sealed class DeliveryCompletedDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<DeliveryCompletedDomainEvent>
{
    public Task HandleAsync(DeliveryCompletedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new DeliveryCompletedIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            DeliveryId = domainEvent.DeliveryId,
            OrderId = domainEvent.OrderId,
            DeliveredAt = domainEvent.OccurredAt,
        });

        return Task.CompletedTask;
    }
}

internal sealed class DeliveryFailedDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<DeliveryFailedDomainEvent>
{
    public Task HandleAsync(DeliveryFailedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new DeliveryFailedIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            DeliveryId = domainEvent.DeliveryId,
            OrderId = domainEvent.OrderId,
            Reason = domainEvent.Reason,
        });

        return Task.CompletedTask;
    }
}
