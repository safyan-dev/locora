using Locora.BuildingBlocks.Contracts.Order;
using Locora.BuildingBlocks.Messaging.Outbox;
using Locora.Order.Domain.Events;
using Locora.SharedKernel.Abstractions.Correlation;
using Locora.SharedKernel.Abstractions.DomainEvents;

namespace Locora.Order.Application.Events;

/// <summary>
/// Translates an internal order fact into a cross-service contract and enqueues it.
/// Handlers never publish directly; the outbox publisher worker does that later.
/// </summary>
internal sealed class OrderPlacedDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<OrderPlacedDomainEvent>
{
    public Task HandleAsync(OrderPlacedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new OrderPlacedIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            OrderId = domainEvent.OrderId,
            CustomerId = domainEvent.CustomerId,
            StoreId = domainEvent.StoreId,
            OrderNumber = domainEvent.OrderNumber,
            DeliveryAddress = domainEvent.DeliveryAddress,
            TotalAmount = domainEvent.TotalAmount,
        });

        return Task.CompletedTask;
    }
}

internal sealed class OrderConfirmedDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<OrderConfirmedDomainEvent>
{
    public Task HandleAsync(OrderConfirmedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new OrderConfirmedIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            OrderId = domainEvent.OrderId,
            StoreId = domainEvent.StoreId,
            OrderNumber = domainEvent.OrderNumber,
        });

        return Task.CompletedTask;
    }
}

internal sealed class OrderReadyDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<OrderReadyDomainEvent>
{
    public Task HandleAsync(OrderReadyDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new OrderReadyIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            OrderId = domainEvent.OrderId,
            StoreId = domainEvent.StoreId,
            OrderNumber = domainEvent.OrderNumber,
        });

        return Task.CompletedTask;
    }
}

internal sealed class OrderCancelledDomainEventHandler(
    IOutboxWriter outbox,
    ICorrelationContext correlation) : IDomainEventHandler<OrderCancelledDomainEvent>
{
    public Task HandleAsync(OrderCancelledDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        outbox.Enqueue(new OrderCancelledIntegrationEvent
        {
            EventId = domainEvent.EventId,
            OccurredAt = domainEvent.OccurredAt,
            CorrelationId = correlation.CorrelationId,
            OrderId = domainEvent.OrderId,
            StoreId = domainEvent.StoreId,
            OrderNumber = domainEvent.OrderNumber,
        });

        return Task.CompletedTask;
    }
}
