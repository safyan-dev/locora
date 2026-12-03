using Locora.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Locora.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class OwnedStoreConfiguration : IEntityTypeConfiguration<OwnedStore>
{
    public void Configure(EntityTypeBuilder<OwnedStore> builder)
    {
        builder.ToTable("owned_stores");

        builder.HasKey(store => store.StoreId);

        builder.Property(store => store.OwnerId)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(store => store.MerchantStatus)
            .HasDefaultValue(OwnedMerchantStatus.Unknown);

        builder.Property(store => store.IsOpen)
            .HasDefaultValue(false);
    }
}
