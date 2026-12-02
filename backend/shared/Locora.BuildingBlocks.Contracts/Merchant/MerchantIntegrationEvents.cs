namespace Locora.BuildingBlocks.Contracts.Merchant;

public sealed record MerchantCreatedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.MerchantCreated;

    public Guid MerchantId { get; init; }

    public string OwnerId { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public int MerchantType { get; init; }
}

public sealed record StoreActivatedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.StoreActivated;

    public Guid StoreId { get; init; }

    public Guid MerchantId { get; init; }

    public string Name { get; init; } = string.Empty;

    public bool IsOpen { get; init; }
}
