using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderEntity = Locora.Order.Domain.Entities.Order;

namespace Locora.Order.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<OrderEntity>
{
    public void Configure(EntityTypeBuilder<OrderEntity> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("orders");
        builder.HasKey(order => order.Id);

        builder.Property(order => order.OrderNumber).IsRequired().HasMaxLength(32);
        builder.Property(order => order.Status).HasConversion<int>().IsRequired();
        builder.Property(order => order.Subtotal).HasPrecision(18, 2).IsRequired();
        builder.Property(order => order.DeliveryFee).HasPrecision(18, 2).IsRequired();
        builder.Property(order => order.TotalAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(order => order.DeliveryAddress).IsRequired().HasMaxLength(300);
        builder.Property(order => order.CustomerNotes).HasMaxLength(1000);
        builder.Property(order => order.CreatedAt).IsRequired();
        builder.Property(order => order.UpdatedAt).IsRequired();

        builder.HasIndex(order => order.OrderNumber).IsUnique();
        builder.HasIndex(order => order.CustomerId);
        builder.HasIndex(order => order.StoreId);
        builder.HasIndex(order => order.Status);

        builder.HasMany(order => order.Items)
            .WithOne()
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(order => order.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
