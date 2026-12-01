using Microsoft.EntityFrameworkCore;

namespace Locora.Merchant.Infrastructure;

public sealed class MerchantDbContext(DbContextOptions<MerchantDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MerchantDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }
}
