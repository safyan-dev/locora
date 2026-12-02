using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Merchant;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Locora.Delivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Locora.Delivery.Infrastructure.Messaging;

/// <summary>
/// Store lifecycle from the merchant service (created, updated): keep the local pickup-address
/// projection current. Both routing keys share one queue so events are applied in order by a
/// single consumer; parallel consumers would race on the upsert.
/// </summary>
internal sealed class DeliveryStoreAddressConsumer(
    RabbitMqConnectionManager connectionManager,
    RabbitMqOptions options,
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : RabbitMqConsumerBase(connectionManager, options, serviceProvider, loggerFactory)
{
    protected override string QueueName => MessagingTopology.Queues.DeliveryStoreAddresses;

    protected override Type EventType => typeof(StoreCreatedIntegrationEvent);

    protected override string[] RoutingKeys =>
    [
        MessagingTopology.RoutingKeys.StoreCreated,
        MessagingTopology.RoutingKeys.StoreUpdated,
    ];

    protected override async Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        DeliveryDbContext dbContext = Services.GetRequiredService<DeliveryDbContext>();
        var stores = dbContext.Set<StoreAddress>();

        (Guid StoreId, string Name, string Address, double? Latitude, double? Longitude, DateTimeOffset OccurredAt) change =
            integrationEvent switch
            {
                StoreCreatedIntegrationEvent created =>
                    (created.StoreId, created.Name, created.Address, created.Latitude, created.Longitude, created.OccurredAt),
                StoreUpdatedIntegrationEvent updated =>
                    (updated.StoreId, updated.Name, updated.Address, updated.Latitude, updated.Longitude, updated.OccurredAt),
                _ => default,
            };

        if (change == default || string.IsNullOrWhiteSpace(change.Address))
        {
            return;
        }

        StoreAddress? existing = await stores
            .FirstOrDefaultAsync(store => store.StoreId == change.StoreId, cancellationToken);

        if (existing is null)
        {
            dbContext.Add(new StoreAddress(
                change.StoreId,
                change.Name,
                change.Address,
                change.Latitude,
                change.Longitude,
                change.OccurredAt));
        }
        else
        {
            existing.SetDetails(
                change.Name,
                change.Address,
                change.Latitude,
                change.Longitude,
                change.OccurredAt);
        }
    }
}

/// <summary>Runs the store address consumer as a hosted service.</summary>
internal sealed class DeliveryStoreAddressWorker(
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : ConsumerHostedService<DeliveryStoreAddressConsumer>(serviceProvider, loggerFactory)
{
}
