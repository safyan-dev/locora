using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Contracts.Catalog;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Locora.Order.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Locora.Order.Infrastructure.Messaging;

/// <summary>
/// Catalog availability changed: keep the local projection current.
/// </summary>
internal sealed class OrderProductAvailabilityConsumer(
    RabbitMqConnectionManager connectionManager,
    RabbitMqOptions options,
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : RabbitMqConsumerBase(connectionManager, options, serviceProvider, loggerFactory)
{
    protected override string QueueName => MessagingTopology.Queues.OrderCatalogAvailability;

    protected override Type EventType => typeof(ProductAvailabilityChangedIntegrationEvent);

    protected override async Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var changed = (ProductAvailabilityChangedIntegrationEvent)integrationEvent;

        OrderDbContext dbContext = Services.GetRequiredService<OrderDbContext>();

        ProductAvailability? existing = await dbContext.Set<ProductAvailability>()
            .FirstOrDefaultAsync(row => row.ProductId == changed.ProductId, cancellationToken);

        if (existing is null)
        {
            dbContext.Add(ProductAvailability.Upsert(
                changed.ProductId, changed.StoreId, changed.IsAvailable, changed.OccurredAt));
        }
        else
        {
            dbContext.Entry(existing).CurrentValues.SetValues(
                ProductAvailability.Upsert(changed.ProductId, changed.StoreId, changed.IsAvailable, changed.OccurredAt));
        }
    }
}

internal sealed class OrderProductAvailabilityWorker(
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : ConsumerHostedService<OrderProductAvailabilityConsumer>(serviceProvider, loggerFactory)
{
}
