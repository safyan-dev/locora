using Locora.Delivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;

namespace Locora.Delivery.Infrastructure.Persistence.Configurations;

internal sealed class DeliveryConfiguration : IEntityTypeConfiguration<DeliveryEntity>
{
    public void Configure(EntityTypeBuilder<DeliveryEntity> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("deliveries");
        builder.HasKey(delivery => delivery.Id);

        builder.Property(delivery => delivery.Status).HasConversion<int>().IsRequired();
        builder.Property(delivery => delivery.PickupAddress).IsRequired().HasMaxLength(300);
        builder.Property(delivery => delivery.DeliveryAddress).IsRequired().HasMaxLength(300);
        builder.Property(delivery => delivery.CreatedAt).IsRequired();
        builder.Property(delivery => delivery.UpdatedAt).IsRequired();
        builder.Property(delivery => delivery.IsReadyForPickup).IsRequired();

        builder.HasIndex(delivery => delivery.OrderId).IsUnique();
        builder.HasIndex(delivery => delivery.CourierId);
        builder.HasIndex(delivery => delivery.Status);

        builder.HasOne<Courier>()
            .WithMany()
            .HasForeignKey(delivery => delivery.CourierId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);

        builder.HasMany(delivery => delivery.History)
            .WithOne()
            .HasForeignKey(entry => entry.DeliveryId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        builder.Navigation(delivery => delivery.History).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
