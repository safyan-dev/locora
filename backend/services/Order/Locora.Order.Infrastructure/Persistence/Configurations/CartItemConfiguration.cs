using Locora.Order.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Locora.Order.Infrastructure.Persistence.Configurations;

internal sealed class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("cart_items");
        builder.HasKey(item => item.Id);

        // New items are added to an already-tracked cart, so EF must treat a set key as an insert.
        // Without this it assumes the row already exists and every add after the first fails with
        // a concurrency error on a zero-row update.
        builder.Property(item => item.Id).ValueGeneratedOnAdd();

        builder.Property(item => item.ProductName).IsRequired().HasMaxLength(150);
        builder.Property(item => item.UnitPrice).HasPrecision(18, 2).IsRequired();
        builder.Property(item => item.Quantity).IsRequired();

        builder.HasIndex(item => item.CartId);
    }
}
