namespace Locora.BuildingBlocks.Messaging.Inbox;

public enum InboxStatus
{
    Processing = 0,
    Processed = 1,
    Failed = 2,
}

public sealed class InboxMessage
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid EventId { get; init; }

    public string EventType { get; init; } = string.Empty;

    public DateTimeOffset ReceivedAt { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ProcessedAt { get; set; }

    public InboxStatus Status { get; set; } = InboxStatus.Processing;

    public string? Error { get; set; }
}
