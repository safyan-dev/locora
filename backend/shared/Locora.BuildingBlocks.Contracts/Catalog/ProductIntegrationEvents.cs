namespace Locora.BuildingBlocks.Contracts.Catalog;

public sealed record ProductCreatedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.ProductCreated;

    public Guid ProductId { get; init; }

    public Guid StoreId { get; init; }

    public Guid CategoryId { get; init; }

    public string Name { get; init; } = string.Empty;
}

public sealed record ProductAvailabilityChangedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.ProductAvailabilityChanged;

    public Guid ProductId { get; init; }

    public Guid StoreId { get; init; }

    public bool IsAvailable { get; init; }
}
