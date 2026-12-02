using Locora.Catalog.Application.Abstractions;
using Locora.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Locora.Catalog.Infrastructure.Persistence.Repositories;

internal sealed class CategoryRepository(CatalogDbContext dbContext) : ICategoryRepository
{
    public Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Categories.FirstOrDefaultAsync(category => category.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Category>> GetByStoreIdAsync(
        Guid storeId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Categories
            .AsNoTracking()
            .Where(category => category.StoreId == storeId)
            .OrderBy(category => category.Name)
            .ToListAsync(cancellationToken);

    public Task<bool> ExistsInStoreAsync(
        Guid categoryId,
        Guid storeId,
        CancellationToken cancellationToken = default) =>
        dbContext.Categories.AnyAsync(
            category => category.Id == categoryId && category.StoreId == storeId,
            cancellationToken);

    public void Add(Category category) => dbContext.Categories.Add(category);

    public void Remove(Category category) => dbContext.Categories.Remove(category);
}
