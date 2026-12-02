using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Microsoft.Extensions.DependencyInjection;
using Locora.BuildingBlocks.Contracts.Delivery;
using Locora.BuildingBlocks.Contracts.Order;
using Locora.BuildingBlocks.Messaging.Abstractions;
using Microsoft.Extensions.Logging;

namespace Locora.Order.Infrastructure.Messaging;

/// <summary>
/// Placeholder external adapter. Demonstrates that a third party (notifications,
/// analytics) can subscribe to integration events without touching domain code.
/// </summary>
internal sealed class LoggingExternalIntegrationAdapter(
    ILogger<LoggingExternalIntegrationAdapter> logger)
    : IIntegrationEventHandler<OrderConfirmedIntegrationEvent>,
      IIntegrationEventHandler<DeliveryCompletedIntegrationEvent>
{
    public Task HandleAsync(OrderConfirmedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        logger.LogInformation("[external] order confirmed: {OrderNumber}", integrationEvent.OrderNumber);

        return Task.CompletedTask;
    }

    public Task HandleAsync(
        DeliveryCompletedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        logger.LogInformation("[external] delivery completed: {DeliveryId}", integrationEvent.DeliveryId);

        return Task.CompletedTask;
    }
}



/// <summary>
/// Consumes the external adapter's routing keys on a dedicated queue, proving that a
/// third-party integration can subscribe with no knowledge of domain code.
/// </summary>
internal sealed class ExternalIntegrationConsumer(
    RabbitMqConnectionManager connectionManager,
    RabbitMqOptions options,
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : RabbitMqConsumerBase(connectionManager, options, serviceProvider, loggerFactory)
{
    protected override string QueueName => MessagingTopology.Queues.ExternalIntegrations;

    protected override Type EventType => typeof(Locora.BuildingBlocks.Contracts.Order.OrderConfirmedIntegrationEvent);

    protected override string[] RoutingKeys =>
    [
        Locora.BuildingBlocks.Contracts.MessagingTopology.RoutingKeys.OrderConfirmed,
        Locora.BuildingBlocks.Contracts.MessagingTopology.RoutingKeys.DeliveryCompleted,
    ];

    protected override async Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        LoggingExternalIntegrationAdapter adapter =
            Services.GetRequiredService<LoggingExternalIntegrationAdapter>();

        if (integrationEvent is Locora.BuildingBlocks.Contracts.Order.OrderConfirmedIntegrationEvent confirmed)
        {
            await adapter.HandleAsync(confirmed, cancellationToken);
        }
        else if (integrationEvent is Locora.BuildingBlocks.Contracts.Delivery.DeliveryCompletedIntegrationEvent completed)
        {
            await adapter.HandleAsync(completed, cancellationToken);
        }
    }
}

internal sealed class ExternalIntegrationWorker(
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
    : ConsumerHostedService<ExternalIntegrationConsumer>(serviceProvider, loggerFactory)
{
}
