namespace Locora.BuildingBlocks.Contracts.Delivery;

public sealed record DeliveryAssignedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.DeliveryAssigned;

    public Guid DeliveryId { get; init; }

    public Guid OrderId { get; init; }

    public Guid CourierId { get; init; }
}

public sealed record DeliveryPickedUpIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.DeliveryPickedUp;

    public Guid DeliveryId { get; init; }

    public Guid OrderId { get; init; }
}

public sealed record DeliveryCompletedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.DeliveryCompleted;

    public Guid DeliveryId { get; init; }

    public Guid OrderId { get; init; }

    public DateTimeOffset DeliveredAt { get; init; }
}

public sealed record DeliveryFailedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.DeliveryFailed;

    public Guid DeliveryId { get; init; }

    public Guid OrderId { get; init; }

    public string? Reason { get; init; }
}
