using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Messaging.Abstractions;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Locora.BuildingBlocks.Messaging.Outbox;

/// <summary>
/// Polls the outbox and publishes pending rows. Publishing is at-least-once: each batch is
/// saved only after its messages were published, so a crash in between republishes them and
/// consumers deduplicate by event id through the inbox. One worker runs per service process.
/// </summary>
public sealed class OutboxPublisherWorker(
    IServiceProvider serviceProvider,
    RabbitMqOptions messagingOptions,
    IConfiguration configuration,
    ILogger<OutboxPublisherWorker> logger) : BackgroundService
{
    private readonly int _batchSize =
        Math.Max(1, configuration.GetValue("Messaging:Outbox:BatchSize", 20));

    private readonly TimeSpan _interval = TimeSpan.FromSeconds(
        Math.Max(0, configuration.GetValue("Messaging:Outbox:IntervalSeconds", 2)));

    private readonly int _maxRetries = Math.Max(1, messagingOptions.RetryLimit);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishPendingAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Outbox publisher iteration failed");
            }

            try
            {
                await Task.Delay(_interval, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task PublishPendingAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        DbContext dbContext = scope.ServiceProvider.GetRequiredService<DbContext>();
        IEventBus eventBus = scope.ServiceProvider.GetRequiredService<IEventBus>();
        IEventSerializer serializer = scope.ServiceProvider.GetRequiredService<IEventSerializer>();

        List<OutboxMessage> messages = await dbContext.Set<OutboxMessage>()
            .Where(message => message.Status == OutboxStatus.Pending)
            .OrderBy(message => message.OccurredAt)
            .Take(_batchSize)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (messages.Count == 0)
        {
            return;
        }

        foreach (OutboxMessage message in messages)
        {
            long startedAt = Environment.TickCount64;

            try
            {
                IIntegrationEvent integrationEvent = serializer.Deserialize(message.Payload, message.EventType);
                await eventBus.PublishAsync(integrationEvent, cancellationToken).ConfigureAwait(false);

                message.Status = OutboxStatus.Published;
                message.ProcessedAt = DateTimeOffset.UtcNow;

                logger.LogInformation(
                    "Published {EventType} {EventId} with correlation {CorrelationId} in {ElapsedMs}ms",
                    message.EventType, message.EventId, message.CorrelationId, Environment.TickCount64 - startedAt);
            }
            catch (Exception exception)
            {
                message.RetryCount++;
                message.Error = exception.Message;

                if (message.RetryCount >= _maxRetries)
                {
                    message.Status = OutboxStatus.Failed;
                }

                logger.LogError(
                    exception,
                    "Failed to publish {EventType} {EventId} (attempt {RetryCount})",
                    message.EventType, message.EventId, message.RetryCount);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
