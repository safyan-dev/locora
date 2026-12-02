namespace Locora.BuildingBlocks.Contracts;

/// <summary>
/// A business fact that has already happened, published for other services or external
/// systems. Contracts never reference domain entities or database models.
/// </summary>
public interface IIntegrationEvent
{
    Guid EventId { get; }

    string EventType { get; }

    DateTimeOffset OccurredAt { get; }

    string CorrelationId { get; }

    Guid? CausationId { get; }

    int EventVersion { get; }
}
