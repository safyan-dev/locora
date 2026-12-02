using Locora.BuildingBlocks.Messaging.Persistence;
using Locora.Order.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using OrderEntity = Locora.Order.Domain.Entities.Order;

namespace Locora.Order.Infrastructure;

public sealed class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<Cart> Carts => Set<Cart>();

    public DbSet<CartItem> CartItems => Set<CartItem>();

    public DbSet<ProductAvailability> ProductAvailabilities => Set<ProductAvailability>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrderDbContext).Assembly);
        modelBuilder.ApplyOutbox();
        modelBuilder.ApplyInbox();

        base.OnModelCreating(modelBuilder);
    }
}
