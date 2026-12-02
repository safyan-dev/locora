using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;

namespace Locora.Order.Domain.Entities;

public sealed class Cart
{
    private readonly List<CartItem> _items = [];

    private Cart()
    {
    }

    public Guid Id { get; private set; }

    public Guid CustomerId { get; private set; }

    public Guid StoreId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyCollection<CartItem> Items => _items.AsReadOnly();

    public static Cart Create(Guid customerId, Guid storeId, IDateTimeProvider timeProvider)
    {
        if (customerId == Guid.Empty)
        {
            throw new DomainException("cart.customer_required", "A cart must belong to a customer.");
        }

        if (storeId == Guid.Empty)
        {
            throw new DomainException("cart.store_required", "A cart must belong to a store.");
        }

        DateTimeOffset now = timeProvider.UtcNow;

        return new Cart
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            StoreId = storeId,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    public void AddItem(
        Guid productId,
        string productName,
        decimal unitPrice,
        int quantity,
        Guid productStoreId,
        IDateTimeProvider timeProvider)
    {
        if (quantity <= 0)
        {
            throw new DomainException("cart.quantity_invalid", "Quantity must be greater than zero.");
        }

        if (_items.Count == 0)
        {
            // An emptied cart belongs to no store; adopt the incoming product's store rather
            // than blocking it with a stale store reference from previously removed items.
            StoreId = productStoreId;
        }
        else
        {
            EnsureSingleStore(productStoreId);
        }

        CartItem? existing = _items.FirstOrDefault(item => item.ProductId == productId);

        if (existing is not null)
        {
            existing.ChangeQuantity(existing.Quantity + quantity);
        }
        else
        {
            _items.Add(new CartItem(Guid.NewGuid(), productId, productName, unitPrice, quantity));
        }

        UpdatedAt = timeProvider.UtcNow;
    }

    public void ChangeItemQuantity(Guid itemId, int quantity, IDateTimeProvider timeProvider)
    {
        CartItem item = _items.FirstOrDefault(candidate => candidate.Id == itemId)
            ?? throw new NotFoundException("cart.item_not_found", "The cart item was not found.");

        item.ChangeQuantity(quantity);
        UpdatedAt = timeProvider.UtcNow;
    }

    public void RemoveItem(Guid itemId, IDateTimeProvider timeProvider)
    {
        CartItem item = _items.FirstOrDefault(candidate => candidate.Id == itemId)
            ?? throw new NotFoundException("cart.item_not_found", "The cart item was not found.");

        _items.Remove(item);
        UpdatedAt = timeProvider.UtcNow;
    }

    public void Clear(IDateTimeProvider timeProvider)
    {
        _items.Clear();
        UpdatedAt = timeProvider.UtcNow;
    }

    public void EnsureOwnedBy(Guid customerId)
    {
        if (CustomerId != customerId)
        {
            throw new ForbiddenException("Only the customer who owns this cart can access it.");
        }
    }

    private void EnsureSingleStore(Guid productStoreId)
    {
        if (productStoreId != Guid.Empty && productStoreId != StoreId)
        {
            throw new DomainException(
                "cart.multiple_stores",
                "A cart can only contain products from a single store.");
        }
    }
}
