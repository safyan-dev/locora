using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;

namespace Locora.Catalog.Domain.Entities;

public sealed class Category
{
    private Category()
    {
    }

    private Category(Guid id, Guid storeId, string name, string? description, DateTimeOffset now)
    {
        Id = id;
        StoreId = storeId;
        Name = name;
        Description = description;
        CreatedAt = now;
    }

    public Guid Id { get; private set; }

    public Guid StoreId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Category Create(Guid storeId, string name, string? description, IDateTimeProvider timeProvider) => storeId == Guid.Empty
            ? throw new DomainException("category.store_required", "A category must belong to a store.")
            : string.IsNullOrWhiteSpace(name)
            ? throw new DomainException("category.name_required", "Category name is required.")
            : new Category(Guid.NewGuid(), storeId, name.Trim(), description?.Trim(), timeProvider.UtcNow);

    public void Update(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("category.name_required", "Category name is required.");
        }

        Name = name.Trim();
        Description = description?.Trim();
    }
}
