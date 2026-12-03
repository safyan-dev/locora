using Locora.Delivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Locora.Delivery.Infrastructure.Persistence.Configurations;

internal sealed class OwnedOrderConfiguration : IEntityTypeConfiguration<OwnedOrder>
{
    public void Configure(EntityTypeBuilder<OwnedOrder> builder)
    {
        builder.ToTable("owned_orders");

        builder.HasKey(order => order.OrderId);

        builder.Property(order => order.CustomerId).IsRequired();

        // The common read path is "which deliveries can this customer see".
        builder.HasIndex(order => order.CustomerId);
    }
}
