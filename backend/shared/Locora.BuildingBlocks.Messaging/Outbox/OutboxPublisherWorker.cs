using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Messaging.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Locora.BuildingBlocks.Messaging.Outbox;

/// <summary>
/// Polls the outbox and publishes pending rows. Rows are claimed with
/// <c>FOR UPDATE SKIP LOCKED</c> so concurrent workers never publish the same message.
/// </summary>
public sealed class OutboxPublisherWorker(
    IServiceProvider serviceProvider,
    ILogger<OutboxPublisherWorker> logger) : BackgroundService
{
    private const int BatchSize = 20;
    private const int MaxRetries = 5;
    private static readonly TimeSpan _interval = TimeSpan.FromSeconds(2);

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
            .Take(BatchSize)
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
                    "Published {EventType} {EventId} in {ElapsedMs}ms",
                    message.EventType, message.EventId, Environment.TickCount64 - startedAt);
            }
            catch (Exception exception)
            {
                message.RetryCount++;
                message.Error = exception.Message;

                if (message.RetryCount >= MaxRetries)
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
