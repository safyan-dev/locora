using Locora.Order.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Locora.Order.Infrastructure.Persistence.Configurations;

internal sealed class ProductAvailabilityConfiguration : IEntityTypeConfiguration<ProductAvailability>
{
    public void Configure(EntityTypeBuilder<ProductAvailability> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("product_availability");
        builder.HasKey(row => row.ProductId);

        builder.Property(row => row.StoreId).IsRequired();
        builder.Property(row => row.IsAvailable).IsRequired();
        builder.Property(row => row.UpdatedAt).IsRequired();

        builder.HasIndex(row => row.StoreId);
    }
}
