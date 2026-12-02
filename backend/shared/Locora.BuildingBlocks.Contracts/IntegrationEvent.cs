namespace Locora.BuildingBlocks.Contracts;

public abstract record IntegrationEvent : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();

    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;

    public string CorrelationId { get; init; } = string.Empty;

    public Guid? CausationId { get; init; }

    public int EventVersion { get; init; } = 1;

    public abstract string EventType { get; }
}
