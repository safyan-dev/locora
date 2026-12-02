using Locora.Catalog.Domain.Entities;

namespace Locora.Catalog.Application.Abstractions;

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Category>> GetByStoreIdAsync(Guid storeId, CancellationToken cancellationToken = default);

    Task<bool> ExistsInStoreAsync(Guid categoryId, Guid storeId, CancellationToken cancellationToken = default);

    void Add(Category category);

    void Remove(Category category);
}
