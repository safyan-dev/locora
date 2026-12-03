using Locora.BuildingBlocks.Messaging.Persistence;
using Locora.Delivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;

namespace Locora.Delivery.Infrastructure;

public sealed class DeliveryDbContext(DbContextOptions<DeliveryDbContext> options) : DbContext(options)
{
    public DbSet<Courier> Couriers => Set<Courier>();

    public DbSet<DeliveryEntity> Deliveries => Set<DeliveryEntity>();

    public DbSet<DeliveryStatusHistory> DeliveryStatusHistories => Set<DeliveryStatusHistory>();

    public DbSet<StoreAddress> StoreAddresses => Set<StoreAddress>();

    public DbSet<OwnedOrder> OwnedOrders => Set<OwnedOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DeliveryDbContext).Assembly);
        modelBuilder.ApplyOutbox();
        modelBuilder.ApplyInbox();

        base.OnModelCreating(modelBuilder);
    }
}
