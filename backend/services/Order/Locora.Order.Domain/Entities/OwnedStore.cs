namespace Locora.Order.Domain.Entities;

/// <summary>
/// Local projection of store ownership, kept current from merchant service events so order
/// queries and status changes can be authorized without a synchronous merchant call.
/// </summary>
public sealed class OwnedStore
{
    private OwnedStore()
    {
    }

    public OwnedStore(Guid storeId, string ownerId)
    {
        StoreId = storeId;
        OwnerId = ownerId;
    }

    public Guid StoreId { get; private set; }

    public string OwnerId { get; private set; } = string.Empty;
}
