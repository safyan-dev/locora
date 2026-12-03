using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Order;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Domain.Entities;
using Locora.SharedKernel.Abstractions.Time;
using Microsoft.EntityFrameworkCore;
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
        DeliveryDbContext dbContext = Services.GetRequiredService<DeliveryDbContext>();
        IDateTimeProvider clock = Services.GetRequiredService<IDateTimeProvider>();

        // Keep the order-ownership projection current: it scopes delivery reads to the
        // customer who placed the order.
        OwnedOrder? ownership = await dbContext.Set<OwnedOrder>()
            .FirstOrDefaultAsync(order => order.OrderId == placed.OrderId, cancellationToken);

        if (ownership is null)
        {
            dbContext.Set<OwnedOrder>().Add(new OwnedOrder(placed.OrderId, placed.CustomerId));
        }

        if (await deliveries.ExistsForOrderAsync(placed.OrderId, cancellationToken))
        {
            return;
        }

        // The pickup address comes from the local store-address projection fed by merchant
        // events. Stores created before that projection existed (or whose events have not
        // landed yet) keep a store reference as a placeholder.
        string? storeAddress = await dbContext.Set<StoreAddress>()
            .Where(store => store.StoreId == placed.StoreId)
            .Select(store => store.Address)
            .FirstOrDefaultAsync(cancellationToken);

        var delivery = DeliveryEntity.Create(
            placed.OrderId,
            string.IsNullOrWhiteSpace(storeAddress) ? $"store:{placed.StoreId}" : storeAddress,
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
