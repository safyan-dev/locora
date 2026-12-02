using Locora.BuildingBlocks.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Locora.BuildingBlocks.Messaging.Inbox;

/// <summary>
/// Runs a consumer handler exactly once per event id. The inbox row and the business change
/// commit together; a duplicate delivery short-circuits without side effects.
/// </summary>
public sealed class InboxGuard(
    DbContext dbContext,
    ILogger<InboxGuard> logger)
{
    public async Task<bool> ExecuteAsync(
        IIntegrationEvent integrationEvent,
        Func<CancellationToken, Task> handle,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);
        ArgumentNullException.ThrowIfNull(handle);

        bool alreadyProcessed = await dbContext.Set<InboxMessage>()
            .AnyAsync(message => message.EventId == integrationEvent.EventId
                && message.Status == InboxStatus.Processed, cancellationToken)
            .ConfigureAwait(false);

        if (alreadyProcessed)
        {
            logger.LogInformation("Skipping duplicate event {EventId}", integrationEvent.EventId);

            return false;
        }

        InboxMessage inbox = new()
        {
            EventId = integrationEvent.EventId,
            EventType = integrationEvent.EventType,
            ReceivedAt = DateTimeOffset.UtcNow,
        };

        dbContext.Add(inbox);

        await handle(cancellationToken).ConfigureAwait(false);

        inbox.Status = InboxStatus.Processed;
        inbox.ProcessedAt = DateTimeOffset.UtcNow;

        // One save -> inbox row + business change + any outbox rows in one transaction.
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return true;
    }
}
