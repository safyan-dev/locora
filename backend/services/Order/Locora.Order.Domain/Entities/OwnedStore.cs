namespace Locora.Order.Domain.Entities;

/// <summary>Merchant lifecycle as seen by this service; mirrors the merchant service enum.</summary>
public enum OwnedMerchantStatus
{
    Unknown = 0,
    Pending = 1,
    Active = 2,
    Suspended = 3,
}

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

    /// <summary>Lifecycle of the owning merchant; Suspended merchants must not operate.</summary>
    public OwnedMerchantStatus MerchantStatus { get; private set; }

    /// <summary>Whether the store currently accepts orders.</summary>
    public bool IsOpen { get; private set; }

    public void UpdateMerchantStatus(OwnedMerchantStatus status)
    {
        MerchantStatus = status;
    }

    public void UpdateOpenStatus(bool isOpen)
    {
        IsOpen = isOpen;
    }
}
