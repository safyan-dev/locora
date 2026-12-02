using Locora.Catalog.Domain.Entities;

namespace Locora.Catalog.Application.Features.Categories.Dtos;

public sealed record CategoryDto(
    Guid Id,
    Guid StoreId,
    string Name,
    string? Description,
    DateTimeOffset CreatedAt)
{
    public static CategoryDto FromDomain(Category category)
    {
        ArgumentNullException.ThrowIfNull(category);

        return new CategoryDto(category.Id, category.StoreId, category.Name, category.Description, category.CreatedAt);
    }
}
