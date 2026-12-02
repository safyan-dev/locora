using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Catalog;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Locora.Order.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Locora.Order.Infrastructure.Messaging;

/// <summary>
/// Catalog product lifecycle (created, updated, availability changed): keep the local
/// projection current. All three routing keys share one queue so events are applied in
/// order by a single consumer; parallel consumers would race on the upsert.
/// </summary>
internal sealed class OrderCatalogProductConsumer(
    RabbitMqConnectionManager connectionManager,
    RabbitMqOptions options,
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : RabbitMqConsumerBase(connectionManager, options, serviceProvider, loggerFactory)
{
    protected override string QueueName => MessagingTopology.Queues.OrderCatalogProducts;

    protected override Type EventType => typeof(ProductCreatedIntegrationEvent);

    protected override string[] RoutingKeys =>
    [
        MessagingTopology.RoutingKeys.ProductCreated,
        MessagingTopology.RoutingKeys.ProductUpdated,
        MessagingTopology.RoutingKeys.ProductAvailabilityChanged,
    ];

    protected override async Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        OrderDbContext dbContext = Services.GetRequiredService<OrderDbContext>();
        var products = dbContext.Set<CatalogProduct>();

        if (integrationEvent is ProductCreatedIntegrationEvent created)
        {
            if (!await products.AnyAsync(p => p.ProductId == created.ProductId, cancellationToken))
            {
                dbContext.Add(new CatalogProduct(
                    created.ProductId,
                    created.StoreId,
                    created.Name,
                    created.Price,
                    isAvailable: true,
                    created.OccurredAt));
            }
        }
        else if (integrationEvent is ProductUpdatedIntegrationEvent updated)
        {
            CatalogProduct? existing = await products
                .FirstOrDefaultAsync(p => p.ProductId == updated.ProductId, cancellationToken);

            if (existing is null)
            {
                dbContext.Add(new CatalogProduct(
                    updated.ProductId, updated.StoreId, updated.Name, updated.Price,
                    isAvailable: true, updated.OccurredAt));
            }
            else
            {
                existing.SetDetails(updated.Name, updated.Price, updated.OccurredAt);
            }
        }
        else if (integrationEvent is ProductAvailabilityChangedIntegrationEvent changed)
        {
            CatalogProduct? existing = await products
                .FirstOrDefaultAsync(p => p.ProductId == changed.ProductId, cancellationToken);

            if (existing is null)
            {
                // Availability can arrive first; name and price follow with product-created.
                dbContext.Add(new CatalogProduct(
                    changed.ProductId, changed.StoreId, string.Empty, 0m,
                    changed.IsAvailable, changed.OccurredAt));
            }
            else
            {
                existing.SetAvailability(changed.IsAvailable, changed.OccurredAt);
            }
        }
    }
}

/// <summary>Runs the catalog product consumer as a hosted service.</summary>
internal sealed class OrderCatalogProductWorker(
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : ConsumerHostedService<OrderCatalogProductConsumer>(serviceProvider, loggerFactory)
{
}
