using Locora.BuildingBlocks.Contracts;
using Locora.BuildingBlocks.Messaging.Abstractions;

namespace Locora.BuildingBlocks.Messaging.Outbox;

public interface IOutboxWriter
{
    void Enqueue(IIntegrationEvent integrationEvent);
}

/// <summary>
/// Writes integration events into the outbox of the DbContext currently in use, so the row
/// commits in the same transaction as the business change.
/// </summary>
public sealed class OutboxWriter(
    Microsoft.EntityFrameworkCore.DbContext dbContext,
    IEventSerializer serializer,
    SharedKernel.Abstractions.Correlation.ICorrelationContext correlation) : IOutboxWriter
{
    public void Enqueue(IIntegrationEvent integrationEvent)
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        var message = new OutboxMessage
        {
            EventId = integrationEvent.EventId,
            EventType = integrationEvent.EventType,
            Payload = serializer.Serialize(integrationEvent),
            CorrelationId = string.IsNullOrWhiteSpace(integrationEvent.CorrelationId)
                ? correlation.CorrelationId
                : integrationEvent.CorrelationId,
            CausationId = integrationEvent.CausationId ?? ParseCausation(correlation.CausationId),
            OccurredAt = integrationEvent.OccurredAt,
        };

        dbContext.Add(message);
    }

    private static Guid? ParseCausation(string? causationId) =>
        Guid.TryParse(causationId, out Guid parsed) ? parsed : null;
}
