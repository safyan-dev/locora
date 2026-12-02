using Locora.Catalog.Domain.Events;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;

namespace Locora.Catalog.Domain.Entities;

public sealed class Product : Locora.SharedKernel.Domain.AggregateRoot
{
    private Product()
    {
    }

    private Product(
        Guid id,
        Guid storeId,
        Guid categoryId,
        string name,
        string description,
        decimal price,
        string? imageUrl,
        DateTimeOffset now)
    {
        Id = id;
        StoreId = storeId;
        CategoryId = categoryId;
        Name = name;
        Description = description;
        Price = price;
        ImageUrl = imageUrl;
        IsAvailable = true;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }

    public Guid StoreId { get; private set; }

    public Guid CategoryId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public decimal Price { get; private set; }

    public string? ImageUrl { get; private set; }

    public bool IsAvailable { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Product Create(
        Guid storeId,
        Guid categoryId,
        string name,
        string description,
        decimal price,
        string? imageUrl,
        IDateTimeProvider timeProvider)
    {
        if (storeId == Guid.Empty || categoryId == Guid.Empty)
        {
            throw new DomainException("product.store_or_category_required",
                "A product must belong to an existing store and category.");
        }

        ValidateName(name);
        ValidatePrice(price);

        Product product = new(
            Guid.NewGuid(), storeId, categoryId, name.Trim(), description.Trim(), price, imageUrl, timeProvider.UtcNow);

        product.Raise(new ProductCreatedDomainEvent(
            product.Id, product.StoreId, product.CategoryId, product.Name, product.Price, product.CreatedAt));

        return product;
    }

    public void Update(string name, string description, decimal price, string? imageUrl, IDateTimeProvider timeProvider)
    {
        ValidateName(name);
        ValidatePrice(price);

        Name = name.Trim();
        Description = description.Trim();
        Price = price;
        ImageUrl = imageUrl;
        UpdatedAt = timeProvider.UtcNow;

        Raise(new ProductUpdatedDomainEvent(Id, StoreId, Name, Price, UpdatedAt));
    }

    public void ChangeAvailability(bool isAvailable, IDateTimeProvider timeProvider)
    {
        IsAvailable = isAvailable;
        UpdatedAt = timeProvider.UtcNow;

        Raise(new CatalogProductAvailabilityChangedDomainEvent(Id, StoreId, isAvailable, UpdatedAt));
    }

    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("product.name_required", "Product name is required.");
        }
    }

    private static void ValidatePrice(decimal price)
    {
        if (price <= 0)
        {
            throw new DomainException("product.price_invalid", "Product price must be greater than zero.");
        }
    }
}
