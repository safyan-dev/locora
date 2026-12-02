namespace Locora.Order.Domain.Entities;

/// <summary>
/// Local projection of catalog availability, kept current from integration events so the
/// checkout path can refuse unavailable products without a synchronous catalog call.
/// </summary>
public sealed class ProductAvailability
{
    private ProductAvailability()
    {
    }

    public Guid ProductId { get; private set; }

    public Guid StoreId { get; private set; }

    public bool IsAvailable { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static ProductAvailability Upsert(
        Guid productId,
        Guid storeId,
        bool isAvailable,
        DateTimeOffset now) => new()
        {
            ProductId = productId,
            StoreId = storeId,
            IsAvailable = isAvailable,
            UpdatedAt = now,
        };
}
