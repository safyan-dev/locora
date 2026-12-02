using Locora.Catalog.Domain.Entities;
using Locora.BuildingBlocks.Messaging.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Locora.Catalog.Infrastructure;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogDbContext).Assembly);
        modelBuilder.ApplyOutbox();
        modelBuilder.ApplyInbox();

        base.OnModelCreating(modelBuilder);
    }
}
