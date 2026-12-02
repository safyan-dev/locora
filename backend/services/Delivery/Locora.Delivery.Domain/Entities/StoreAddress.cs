namespace Locora.Delivery.Domain.Entities;

/// <summary>
/// Local projection of a store's pickup address, kept current from merchant service events so
/// deliveries can carry a real pickup address without a synchronous merchant call.
/// </summary>
public sealed class StoreAddress
{
    private StoreAddress()
    {
    }

    public StoreAddress(
        Guid storeId,
        string name,
        string address,
        double? latitude,
        double? longitude,
        DateTimeOffset updatedAt)
    {
        StoreId = storeId;
        Name = name;
        Address = address;
        Latitude = latitude;
        Longitude = longitude;
        UpdatedAt = updatedAt;
    }

    public Guid StoreId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Address { get; private set; } = string.Empty;

    public double? Latitude { get; private set; }

    public double? Longitude { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public void SetDetails(
        string name,
        string address,
        double? latitude,
        double? longitude,
        DateTimeOffset updatedAt)
    {
        Name = name;
        Address = address;
        Latitude = latitude;
        Longitude = longitude;
        UpdatedAt = updatedAt;
    }
}
