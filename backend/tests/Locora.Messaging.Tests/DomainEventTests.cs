using Locora.Catalog.Domain.Events;
using Locora.Delivery.Domain.Events;
using Locora.Merchant.Domain.Events;
using Locora.Order.Domain.Events;
using Locora.SharedKernel.Abstractions.Time;
using Xunit;
using CatalogProductEntity = Locora.Catalog.Domain.Entities.Product;
using CourierEntity = Locora.Delivery.Domain.Entities.Courier;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;
using MerchantEntity = Locora.Merchant.Domain.Entities.Merchant;
using OrderEntity = Locora.Order.Domain.Entities.Order;
using StoreEntity = Locora.Merchant.Domain.Entities.Store;

namespace Locora.Messaging.Tests;

/// <summary>Every business operation that should raise a domain event does.</summary>
public sealed class DomainEventTests
{
    private sealed class Clock : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
    }

    private readonly Clock _clock = new();

    [Fact]
    public void Merchant_lifecycle_raises_the_expected_events()
    {
        var merchant = MerchantEntity.Create(
            "owner-1", "Bistro", "Neighbourhood restaurant",
            Merchant.Domain.Enums.MerchantType.Restaurant, "hi@bistro.test", "+15550001", _clock);
        Assert.IsType<MerchantCreatedDomainEvent>(Assert.Single(merchant.DomainEvents));
        merchant.ClearDomainEvents();

        merchant.Activate(_clock);
        Assert.IsType<MerchantStatusChangedDomainEvent>(Assert.Single(merchant.DomainEvents));
        merchant.ClearDomainEvents();

        var store = StoreEntity.Create(merchant, "Downtown", "1 Main St", null, null, null, null, _clock);
        StoreCreatedDomainEvent created = Assert.IsType<StoreCreatedDomainEvent>(Assert.Single(store.DomainEvents));
        Assert.Equal(store.Id, created.StoreId);
        Assert.Equal(merchant.OwnerId, created.OwnerId);
        store.ClearDomainEvents();

        store.Update("Uptown", "2 Main St", null, null, null, null, _clock);
        Assert.IsType<StoreUpdatedDomainEvent>(Assert.Single(store.DomainEvents));
        store.ClearDomainEvents();

        store.ChangeStatus(true, _clock);
        Assert.IsType<StoreActivatedDomainEvent>(Assert.Single(store.DomainEvents));
        store.ClearDomainEvents();

        store.ChangeStatus(false, _clock);
        Assert.IsType<StoreClosedDomainEvent>(Assert.Single(store.DomainEvents));

        merchant.Suspend(_clock);
        Assert.IsType<MerchantStatusChangedDomainEvent>(Assert.Single(merchant.DomainEvents));
    }

    [Fact]
    public void Product_lifecycle_raises_the_expected_events()
    {
        var storeId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();

        var product = CatalogProductEntity.Create(
            storeId, categoryId, "Espresso", "Dark roast", 3.20m, null, _clock);
        Assert.IsType<ProductCreatedDomainEvent>(Assert.Single(product.DomainEvents));
        product.ClearDomainEvents();

        product.Update("Lungo", "Longer pull", 3.60m, null, _clock);
        ProductUpdatedDomainEvent updated = Assert.IsType<ProductUpdatedDomainEvent>(Assert.Single(product.DomainEvents));
        Assert.Equal(3.60m, updated.Price);
        product.ClearDomainEvents();

        product.ChangeAvailability(false, _clock);
        Assert.IsType<CatalogProductAvailabilityChangedDomainEvent>(Assert.Single(product.DomainEvents));
    }

    [Fact]
    public void Delivery_lifecycle_raises_the_expected_events()
    {
        var delivery = DeliveryEntity.Create(Guid.NewGuid(), "Kitchen", "Customer", _clock);
        Assert.Empty(delivery.DomainEvents);
        Assert.Single(delivery.History);

        var courier = CourierEntity.Register(Guid.NewGuid(), "Sam Rider", "+15550000", _clock);
        delivery.Assign(courier, _clock);
        Assert.IsType<DeliveryAssignedDomainEvent>(Assert.Single(delivery.DomainEvents));
        delivery.ClearDomainEvents();

        delivery.MarkPickedUp(_clock);
        Assert.IsType<DeliveryPickedUpDomainEvent>(Assert.Single(delivery.DomainEvents));
        delivery.ClearDomainEvents();

        delivery.MarkInTransit(_clock);
        Assert.Empty(delivery.DomainEvents);

        delivery.MarkFailed("Nobody home", _clock);
        DeliveryFailedDomainEvent failed = Assert.IsType<DeliveryFailedDomainEvent>(Assert.Single(delivery.DomainEvents));
        Assert.Equal("Nobody home", failed.Reason);
    }

    [Fact]
    public void Order_cancellation_raises_the_expected_event()
    {
        var order = OrderEntity.Place(
            Guid.NewGuid(), Guid.NewGuid(), "LOC-1", "9 Elm St", null, 2m,
            [(Guid.NewGuid(), "Item", 10m, 1)], _clock);
        order.ClearDomainEvents();

        order.Cancel(_clock);
        Assert.IsType<OrderCancelledDomainEvent>(Assert.Single(order.DomainEvents));
    }
}
