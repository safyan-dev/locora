using Locora.Delivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Locora.Delivery.Infrastructure.Persistence.Configurations;

internal sealed class DeliveryStatusHistoryConfiguration : IEntityTypeConfiguration<DeliveryStatusHistory>
{
    public void Configure(EntityTypeBuilder<DeliveryStatusHistory> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("delivery_status_history");
        builder.HasKey(entry => entry.Id);

        // A key that is already populated makes EF treat the entry as an existing row and
        // emit UPDATE. Leaving key generation to persistence marks new entries as inserts.
        builder.Property(entry => entry.Id).ValueGeneratedOnAdd();

        builder.Property(entry => entry.Status).HasConversion<int>().IsRequired();
        builder.Property(entry => entry.Notes).HasMaxLength(1000);
        builder.Property(entry => entry.CreatedAt).IsRequired();

        builder.HasIndex(entry => entry.DeliveryId);
    }
}
