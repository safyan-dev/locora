namespace Locora.BuildingBlocks.Contracts.Merchant;

public sealed record MerchantCreatedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.MerchantCreated;

    public Guid MerchantId { get; init; }

    public string OwnerId { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public int MerchantType { get; init; }
}

/// <summary>Merchant lifecycle changed (Pending → Active/Suspended); consumers keep
/// projections current so suspended merchants are blocked downstream.</summary>
public sealed record MerchantStatusChangedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.MerchantStatusChanged;

    public Guid MerchantId { get; init; }

    public string OwnerId { get; init; } = string.Empty;

    public int Status { get; init; }
}

public sealed record StoreCreatedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.StoreCreated;

    public Guid StoreId { get; init; }

    public Guid MerchantId { get; init; }

    public string OwnerId { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Address { get; init; } = string.Empty;

    public double? Latitude { get; init; }

    public double? Longitude { get; init; }
}

public sealed record StoreUpdatedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.StoreUpdated;

    public Guid StoreId { get; init; }

    public Guid MerchantId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Address { get; init; } = string.Empty;

    public double? Latitude { get; init; }

    public double? Longitude { get; init; }
}

public sealed record StoreActivatedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.StoreActivated;

    public Guid StoreId { get; init; }

    public Guid MerchantId { get; init; }

    public string Name { get; init; } = string.Empty;

    public bool IsOpen { get; init; }
}

public sealed record StoreClosedIntegrationEvent : IntegrationEvent
{
    public override string EventType => MessagingTopology.RoutingKeys.StoreClosed;

    public Guid StoreId { get; init; }

    public Guid MerchantId { get; init; }

    public string Name { get; init; } = string.Empty;
}
