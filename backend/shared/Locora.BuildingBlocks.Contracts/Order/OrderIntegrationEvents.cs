namespace Locora.BuildingBlocks.Contracts.Order;

public sealed record OrderPlacedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.OrderPlaced;

    public Guid OrderId { get; init; }

    public Guid CustomerId { get; init; }

    public Guid StoreId { get; init; }

    public string OrderNumber { get; init; } = string.Empty;

    public string DeliveryAddress { get; init; } = string.Empty;

    public decimal TotalAmount { get; init; }
}

public sealed record OrderConfirmedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.OrderConfirmed;

    public Guid OrderId { get; init; }

    public Guid StoreId { get; init; }

    public string OrderNumber { get; init; } = string.Empty;
}

public sealed record OrderReadyIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.OrderReady;

    public Guid OrderId { get; init; }

    public Guid StoreId { get; init; }

    public string OrderNumber { get; init; } = string.Empty;
}

public sealed record OrderCancelledIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.OrderCancelled;

    public Guid OrderId { get; init; }

    public Guid StoreId { get; init; }

    public string OrderNumber { get; init; } = string.Empty;
}
