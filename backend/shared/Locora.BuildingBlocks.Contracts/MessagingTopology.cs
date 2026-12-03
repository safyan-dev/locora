namespace Locora.BuildingBlocks.Contracts;

/// <summary>
/// Exchange, queue and routing-key names. Producers and consumers agree here so topology
/// stays in one place.
/// </summary>
public static class MessagingTopology
{
    public const string Exchange = "local-commerce.events";

    public const string DeadLetterExchange = "local-commerce.events.dlx";

    public static class RoutingKeys
    {
        public const string MerchantCreated = "merchant.created";
        public const string MerchantStatusChanged = "merchant.status-changed";
        public const string StoreCreated = "merchant.store-created";
        public const string StoreUpdated = "merchant.store-updated";
        public const string StoreActivated = "store.activated";
        public const string StoreClosed = "store.closed";
        public const string ProductCreated = "catalog.product-created";
        public const string ProductUpdated = "catalog.product-updated";
        public const string ProductAvailabilityChanged = "catalog.product-availability-changed";
        public const string OrderPlaced = "order.placed";
        public const string OrderConfirmed = "order.confirmed";
        public const string OrderReady = "order.ready";
        public const string OrderCancelled = "order.cancelled";
        public const string DeliveryAssigned = "delivery.assigned";
        public const string DeliveryPickedUp = "delivery.picked-up";
        public const string DeliveryCompleted = "delivery.completed";
        public const string DeliveryFailed = "delivery.failed";
    }

    public static class Queues
    {
        public const string DeliveryOrderPlaced = "delivery.order-placed";
        public const string DeliveryOrderReady = "delivery.order-ready";
        public const string DeliveryStoreAddresses = "delivery.store-addresses";
        public const string OrderCatalogAvailability = "order.catalog-availability";
        public const string OrderCatalogProducts = "order.catalog-products";
        public const string OrderStoreOwnership = "order.store-ownership";
        public const string CatalogStoreOwnership = "catalog.store-ownership";
        public const string ExternalIntegrations = "external.integrations";
    }
}
