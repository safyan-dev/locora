using Locora.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Locora.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("products");
        builder.HasKey(product => product.Id);

        builder.Property(product => product.Name).IsRequired().HasMaxLength(150);
        builder.Property(product => product.Description).IsRequired().HasMaxLength(2000);
        builder.Property(product => product.Price).HasPrecision(18, 2).IsRequired();
        builder.Property(product => product.ImageUrl).HasMaxLength(500);
        builder.Property(product => product.IsAvailable).IsRequired();
        builder.Property(product => product.CreatedAt).IsRequired();
        builder.Property(product => product.UpdatedAt).IsRequired();

        builder.HasIndex(product => product.StoreId);
        builder.HasIndex(product => product.CategoryId);
        builder.HasIndex(product => product.IsAvailable);

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(product => product.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // The store lives in the Merchant service; the local projection is the referential
        // anchor, so the database itself rejects products pointing at unknown stores.
        builder.HasOne<OwnedStore>()
            .WithMany()
            .HasForeignKey(product => product.StoreId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
