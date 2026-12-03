using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Merchant;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Locora.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Locora.Catalog.Infrastructure.Messaging;

/// <summary>
/// Keeps the local store projection current from merchant service events: who owns the
/// store, whether it is open, and where the owning merchant sits in its lifecycle.
/// </summary>
internal sealed class CatalogStoreOwnershipConsumer(
    RabbitMqConnectionManager connectionManager,
    RabbitMqOptions options,
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : RabbitMqConsumerBase(connectionManager, options, serviceProvider, loggerFactory)
{
    protected override string QueueName => MessagingTopology.Queues.CatalogStoreOwnership;

    protected override Type EventType => typeof(StoreCreatedIntegrationEvent);

    protected override string[] RoutingKeys =>
    [
        MessagingTopology.RoutingKeys.StoreCreated,
        MessagingTopology.RoutingKeys.StoreActivated,
        MessagingTopology.RoutingKeys.StoreClosed,
        MessagingTopology.RoutingKeys.MerchantStatusChanged,
    ];

    protected override async Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        CatalogDbContext dbContext = Services.GetRequiredService<CatalogDbContext>();

        if (integrationEvent is StoreCreatedIntegrationEvent created)
        {
            bool exists = await dbContext.Set<OwnedStore>()
                .AnyAsync(store => store.StoreId == created.StoreId, cancellationToken);

            if (!exists)
            {
                dbContext.Add(new OwnedStore(created.StoreId, created.OwnerId));
            }
        }
        else if (integrationEvent is StoreActivatedIntegrationEvent activated)
        {
            await ApplyOpenStatusAsync(dbContext, activated.StoreId, true, cancellationToken);
        }
        else if (integrationEvent is StoreClosedIntegrationEvent closed)
        {
            await ApplyOpenStatusAsync(dbContext, closed.StoreId, false, cancellationToken);
        }
        else if (integrationEvent is MerchantStatusChangedIntegrationEvent statusChanged)
        {
            // OwnerId uniquely identifies the merchant (one merchant per owner), so every
            // store projected for this owner belongs to the merchant whose status changed.
            List<OwnedStore> stores = await dbContext.Set<OwnedStore>()
                .Where(store => store.OwnerId == statusChanged.OwnerId)
                .ToListAsync(cancellationToken);

            foreach (OwnedStore store in stores)
            {
                store.UpdateMerchantStatus((OwnedMerchantStatus)statusChanged.Status);
            }
        }
    }

    private static async Task ApplyOpenStatusAsync(
        CatalogDbContext dbContext,
        Guid storeId,
        bool isOpen,
        CancellationToken cancellationToken)
    {
        // Look up by StoreId: FindAsync would search the primary key, which is the row's
        // own identifier, not the referenced store.
        OwnedStore? store = await dbContext.Set<OwnedStore>()
            .FirstOrDefaultAsync(store => store.StoreId == storeId, cancellationToken);

        store?.UpdateOpenStatus(isOpen);
    }
}

/// <summary>Runs the ownership consumer as a hosted service.</summary>
internal sealed class CatalogStoreOwnershipWorker(
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : ConsumerHostedService<CatalogStoreOwnershipConsumer>(serviceProvider, loggerFactory)
{
}
