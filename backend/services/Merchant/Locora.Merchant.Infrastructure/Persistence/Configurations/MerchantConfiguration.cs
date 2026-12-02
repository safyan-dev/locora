using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MerchantEntity = Locora.Merchant.Domain.Entities.Merchant;
using StoreEntity = Locora.Merchant.Domain.Entities.Store;

namespace Locora.Merchant.Infrastructure.Persistence.Configurations;

internal sealed class MerchantConfiguration : IEntityTypeConfiguration<MerchantEntity>
{
    public void Configure(EntityTypeBuilder<MerchantEntity> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("merchants");

        builder.HasKey(merchant => merchant.Id);

        builder.Property(merchant => merchant.OwnerId).IsRequired().HasMaxLength(128);
        builder.Property(merchant => merchant.Name).IsRequired().HasMaxLength(150);
        builder.Property(merchant => merchant.Description).IsRequired().HasMaxLength(1000);
        builder.Property(merchant => merchant.Email).IsRequired().HasMaxLength(256);
        builder.Property(merchant => merchant.ImageUrl).HasMaxLength(500);

        builder.Property(merchant => merchant.PhoneNumber).IsRequired().HasMaxLength(32);
        builder.Property(merchant => merchant.MerchantType).HasConversion<int>().IsRequired();
        builder.Property(merchant => merchant.Status).HasConversion<int>().IsRequired();
        builder.Property(merchant => merchant.CreatedAt).IsRequired();
        builder.Property(merchant => merchant.UpdatedAt).IsRequired();

        builder.HasIndex(merchant => merchant.OwnerId).IsUnique();
        builder.HasIndex(merchant => merchant.MerchantType);
        builder.HasIndex(merchant => merchant.Status);

        builder.HasMany<StoreEntity>()
            .WithOne()
            .HasForeignKey(store => store.MerchantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
