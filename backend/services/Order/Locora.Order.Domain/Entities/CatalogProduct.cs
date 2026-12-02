namespace Locora.Order.Domain.Entities;

/// <summary>
/// Local projection of a catalog product, kept current from catalog service events so the
/// checkout path can validate and price items without a synchronous catalog call.
/// </summary>
public sealed class CatalogProduct
{
    private CatalogProduct()
    {
    }

    public CatalogProduct(
        Guid productId,
        Guid storeId,
        string name,
        decimal price,
        bool isAvailable,
        DateTimeOffset now)
    {
        ProductId = productId;
        StoreId = storeId;
        Name = name;
        Price = price;
        IsAvailable = isAvailable;
        UpdatedAt = now;
    }

    public Guid ProductId { get; private set; }

    public Guid StoreId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public decimal Price { get; private set; }

    public bool IsAvailable { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public void SetAvailability(bool isAvailable, DateTimeOffset now)
    {
        IsAvailable = isAvailable;
        UpdatedAt = now;
    }

    public void SetDetails(string name, decimal price, DateTimeOffset now)
    {
        Name = name;
        Price = price;
        UpdatedAt = now;
    }
}
