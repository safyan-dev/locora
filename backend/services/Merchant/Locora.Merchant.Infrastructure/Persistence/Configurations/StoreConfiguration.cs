using Locora.Merchant.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Locora.Merchant.Infrastructure.Persistence.Configurations;

internal sealed class StoreConfiguration : IEntityTypeConfiguration<Store>
{
    public void Configure(EntityTypeBuilder<Store> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("stores");

        builder.HasKey(store => store.Id);

        builder.Property(store => store.Name).IsRequired().HasMaxLength(150);
        builder.Property(store => store.Address).IsRequired().HasMaxLength(300);
        builder.Property(store => store.IsOpen).IsRequired();
        builder.Property(store => store.CreatedAt).IsRequired();
        builder.Property(store => store.UpdatedAt).IsRequired();

        builder.HasIndex(store => store.MerchantId);
    }
}
