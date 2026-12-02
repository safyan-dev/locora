using Locora.Delivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Locora.Delivery.Infrastructure.Persistence.Configurations;

internal sealed class CourierConfiguration : IEntityTypeConfiguration<Courier>
{
    public void Configure(EntityTypeBuilder<Courier> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("couriers");
        builder.HasKey(courier => courier.Id);

        builder.Property(courier => courier.Name).IsRequired().HasMaxLength(150);
        builder.Property(courier => courier.PhoneNumber).IsRequired().HasMaxLength(32);
        builder.Property(courier => courier.IsAvailable).IsRequired();
        builder.Property(courier => courier.CreatedAt).IsRequired();

        builder.HasIndex(courier => courier.UserId).IsUnique();
        builder.HasIndex(courier => courier.IsAvailable);
    }
}
