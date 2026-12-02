using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Merchant;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Locora.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Locora.Catalog.Infrastructure.Messaging;

/// <summary>
/// Store was created by the merchant service: record its owner for authorization.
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

    protected override async Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var created = (StoreCreatedIntegrationEvent)integrationEvent;

        CatalogDbContext dbContext = Services.GetRequiredService<CatalogDbContext>();

        bool exists = await dbContext.Set<OwnedStore>()
            .AnyAsync(store => store.StoreId == created.StoreId, cancellationToken);

        if (!exists)
        {
            dbContext.Add(new OwnedStore(created.StoreId, created.OwnerId));
        }
    }
}

/// <summary>Runs the ownership consumer as a hosted service.</summary>
internal sealed class CatalogStoreOwnershipWorker(
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : ConsumerHostedService<CatalogStoreOwnershipConsumer>(serviceProvider, loggerFactory)
{
}
