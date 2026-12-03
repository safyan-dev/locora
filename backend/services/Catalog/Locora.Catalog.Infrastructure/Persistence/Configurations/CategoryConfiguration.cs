using Locora.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Locora.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("categories");
        builder.HasKey(category => category.Id);

        builder.Property(category => category.Name).IsRequired().HasMaxLength(150);
        builder.Property(category => category.Description).HasMaxLength(1000);
        builder.Property(category => category.CreatedAt).IsRequired();

        builder.HasIndex(category => category.StoreId);

        // The store lives in the Merchant service; the local projection is the referential
        // anchor, so the database itself rejects categories pointing at unknown stores.
        builder.HasOne<OwnedStore>()
            .WithMany()
            .HasForeignKey(category => category.StoreId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
