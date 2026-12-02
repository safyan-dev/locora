using Locora.Delivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Locora.Delivery.Infrastructure.Persistence.Configurations;

internal sealed class StoreAddressConfiguration : IEntityTypeConfiguration<StoreAddress>
{
    public void Configure(EntityTypeBuilder<StoreAddress> builder)
    {
        builder.ToTable("store_addresses");

        builder.HasKey(store => store.StoreId);

        builder.Property(store => store.Name)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(store => store.Address)
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(store => store.Latitude);

        builder.Property(store => store.Longitude);

        builder.Property(store => store.UpdatedAt);
    }
}
