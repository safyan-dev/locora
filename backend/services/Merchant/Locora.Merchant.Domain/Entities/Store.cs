using Locora.Merchant.Domain.Events;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;

namespace Locora.Merchant.Domain.Entities;

public sealed class Store : Locora.SharedKernel.Domain.AggregateRoot
{
    private Store()
    {
    }

    private Store(
        Guid id,
        Guid merchantId,
        string name,
        string address,
        double? latitude,
        double? longitude,
        TimeOnly? openingTime,
        TimeOnly? closingTime,
        DateTimeOffset now)
    {
        Id = id;
        MerchantId = merchantId;
        Name = name;
        Address = address;
        Latitude = latitude;
        Longitude = longitude;
        OpeningTime = openingTime;
        ClosingTime = closingTime;
        IsOpen = false;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }

    public Guid MerchantId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Address { get; private set; } = string.Empty;

    public double? Latitude { get; private set; }

    public double? Longitude { get; private set; }

    public bool IsOpen { get; private set; }

    public TimeOnly? OpeningTime { get; private set; }

    public TimeOnly? ClosingTime { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Store Create(
        Merchant merchant,
        string name,
        string address,
        double? latitude,
        double? longitude,
        TimeOnly? openingTime,
        TimeOnly? closingTime,
        IDateTimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(merchant);
        ArgumentNullException.ThrowIfNull(timeProvider);
        merchant.EnsureCanCreateStore();

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("store.name_required", "Store name is required.");
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            throw new DomainException("store.address_required", "Store address is required.");
        }

        Store store = new(
            Guid.NewGuid(),
            merchant.Id,
            name.Trim(),
            address.Trim(),
            latitude,
            longitude,
            openingTime,
            closingTime,
            timeProvider.UtcNow);

        store.Raise(new StoreCreatedDomainEvent(
            store.Id,
            merchant.Id,
            merchant.OwnerId,
            store.Name,
            store.Address,
            store.Latitude,
            store.Longitude,
            store.CreatedAt));

        return store;
    }

    public void Update(
        string name,
        string address,
        double? latitude,
        double? longitude,
        TimeOnly? openingTime,
        TimeOnly? closingTime,
        IDateTimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("store.name_required", "Store name is required.");
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            throw new DomainException("store.address_required", "Store address is required.");
        }

        Name = name.Trim();
        Address = address.Trim();
        Latitude = latitude;
        Longitude = longitude;
        OpeningTime = openingTime;
        ClosingTime = closingTime;
        UpdatedAt = timeProvider.UtcNow;

        Raise(new StoreUpdatedDomainEvent(
            Id,
            MerchantId,
            Name,
            Address,
            Latitude,
            Longitude,
            UpdatedAt));
    }

    public void ChangeStatus(bool isOpen, IDateTimeProvider timeProvider)
    {
        if (IsOpen == isOpen)
        {
            return;
        }

        IsOpen = isOpen;
        UpdatedAt = timeProvider.UtcNow;

        if (isOpen)
        {
            Raise(new StoreActivatedDomainEvent(Id, MerchantId, Name, isOpen, UpdatedAt));
        }
        else
        {
            Raise(new StoreClosedDomainEvent(Id, MerchantId, Name, UpdatedAt));
        }
    }
}
