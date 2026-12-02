namespace Locora.BuildingBlocks.Messaging.Outbox;

public enum OutboxStatus
{
    Pending = 0,
    Published = 1,
    Failed = 2,
}

public sealed class OutboxMessage
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid EventId { get; init; }

    public string EventType { get; init; } = string.Empty;

    public string Payload { get; init; } = string.Empty;

    public string CorrelationId { get; init; } = string.Empty;

    public Guid? CausationId { get; init; }

    public DateTimeOffset OccurredAt { get; init; }

    public DateTimeOffset? ProcessedAt { get; set; }

    public int RetryCount { get; set; }

    public string? Error { get; set; }

    public OutboxStatus Status { get; set; } = OutboxStatus.Pending;
}
