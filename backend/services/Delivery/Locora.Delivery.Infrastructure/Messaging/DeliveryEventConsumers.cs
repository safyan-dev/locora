using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Order;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Locora.Delivery.Application.Abstractions;
using Locora.SharedKernel.Abstractions.Time;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;

namespace Locora.Delivery.Infrastructure.Messaging;

/// <summary>
/// Order was placed: create the delivery record for it.
/// </summary>
internal sealed class DeliveryOrderPlacedConsumer(
    RabbitMqConnectionManager connectionManager,
    RabbitMqOptions options,
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : RabbitMqConsumerBase(connectionManager, options, serviceProvider, loggerFactory)
{
    protected override string QueueName => "delivery.order-placed";

    protected override Type EventType => typeof(OrderPlacedIntegrationEvent);

    protected override async Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var placed = (OrderPlacedIntegrationEvent)integrationEvent;

        IDeliveryRepository deliveries = Services.GetRequiredService<IDeliveryRepository>();
        IDateTimeProvider clock = Services.GetRequiredService<IDateTimeProvider>();

        if (await deliveries.ExistsForOrderAsync(placed.OrderId, cancellationToken))
        {
            return;
        }

        // Order does not carry the store's street address; keep a store reference until the
        // Merchant lookup is available (documented limitation).
        var delivery = DeliveryEntity.Create(
            placed.OrderId,
            $"store:{placed.StoreId}",
            placed.DeliveryAddress,
            clock);

        deliveries.Add(delivery);
    }
}

/// <summary>
/// Order is ready: flag its delivery as ready for pickup.
/// </summary>
internal sealed class DeliveryOrderReadyConsumer(
    RabbitMqConnectionManager connectionManager,
    RabbitMqOptions options,
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : RabbitMqConsumerBase(connectionManager, options, serviceProvider, loggerFactory)
{
    protected override string QueueName => "delivery.order-ready";

    protected override Type EventType => typeof(OrderReadyIntegrationEvent);

    protected override async Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var ready = (OrderReadyIntegrationEvent)integrationEvent;

        IDeliveryRepository deliveries = Services.GetRequiredService<IDeliveryRepository>();
        IDateTimeProvider clock = Services.GetRequiredService<IDateTimeProvider>();

        DeliveryEntity? delivery = await deliveries.GetByOrderIdAsync(ready.OrderId, cancellationToken);

        delivery?.MarkReadyForPickup(clock);
    }
}

/// <summary>Runs both delivery consumers as hosted services.</summary>
internal sealed class DeliveryOrderPlacedWorker(
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : ConsumerHostedService<DeliveryOrderPlacedConsumer>(serviceProvider, loggerFactory)
{
}

internal sealed class DeliveryOrderReadyWorker(
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : ConsumerHostedService<DeliveryOrderReadyConsumer>(serviceProvider, loggerFactory)
{
}
