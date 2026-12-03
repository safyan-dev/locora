using Locora.Catalog.Domain.Entities;
using Locora.Catalog.Infrastructure;
using Locora.Delivery.Infrastructure;
using Locora.Identity.Domain.Entities;
using Locora.Identity.Infrastructure;
using Locora.Identity.Infrastructure.Security;
using Locora.Merchant.Infrastructure;
using Locora.Order.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Locora.Seed;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        bool reset = args.Contains("--reset");

        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

        builder.Configuration
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables();

        builder.Logging.ClearProviders();
        builder.Logging.AddSimpleConsole(options => options.SingleLine = true);
        builder.Logging.SetMinimumLevel(LogLevel.Information);

        string merchantConnection = Connection(builder.Configuration, "MerchantDb");
        string catalogConnection = Connection(builder.Configuration, "CatalogDb");
        string orderConnection = Connection(builder.Configuration, "OrderDb");
        string deliveryConnection = Connection(builder.Configuration, "DeliveryDb");
        string identityConnection = Connection(builder.Configuration, "IdentityDb");

        builder.Services.AddDbContext<MerchantDbContext>(options => options.UseNpgsql(merchantConnection));
        builder.Services.AddDbContext<CatalogDbContext>(options => options.UseNpgsql(catalogConnection));
        builder.Services.AddDbContext<OrderDbContext>(options => options.UseNpgsql(orderConnection));
        builder.Services.AddDbContext<DeliveryDbContext>(options => options.UseNpgsql(deliveryConnection));
        builder.Services.AddDbContext<IdentityDbContext>(options => options.UseNpgsql(identityConnection));

        var provider = builder.Build().Services;
        await using AsyncServiceScope scope = provider.CreateAsyncScope();

        var merchantDb = scope.ServiceProvider.GetRequiredService<MerchantDbContext>();
        var catalogDb = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var orderDb = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var deliveryDb = scope.ServiceProvider.GetRequiredService<DeliveryDbContext>();
        var identityDb = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        await SeedAccountsAsync(identityDb);

        if (reset)
        {
            await ResetAsync(merchantDb, catalogDb, orderDb, deliveryDb);
        }

        var options = new SeedOptions();
        var dataset = new SeedData(new DevelopmentClock(), options).Build();

        foreach (var (merchant, stores) in dataset.Merchants)
        {
            merchantDb.Merchants.Add(merchant);
            merchantDb.Stores.AddRange(stores);

            // Cross-service ownership is normally event-fed; the seeder writes the projection
            // directly so the seeded stores are manageable straight away. Open status and
            // merchant lifecycle are mirrored so purchase-time checks see the real state.
            foreach (var store in stores)
            {
                var catalogStore = new OwnedStore(store.Id, merchant.OwnerId);
                catalogStore.UpdateOpenStatus(store.IsOpen);
                catalogStore.UpdateMerchantStatus((Locora.Catalog.Domain.Entities.OwnedMerchantStatus)merchant.Status);
                catalogDb.Set<OwnedStore>().Add(catalogStore);

                var orderStore = new Locora.Order.Domain.Entities.OwnedStore(store.Id, merchant.OwnerId);
                orderStore.UpdateOpenStatus(store.IsOpen);
                orderStore.UpdateMerchantStatus((Locora.Order.Domain.Entities.OwnedMerchantStatus)merchant.Status);
                orderDb.Set<Locora.Order.Domain.Entities.OwnedStore>().Add(orderStore);
            }
        }

        foreach (Category category in dataset.Categories)
        {
            catalogDb.Categories.Add(category);
        }

        await catalogDb.SaveChangesAsync();

        foreach (Product product in dataset.Products)
        {
            catalogDb.Products.Add(product);
        }

        // Order prices from its own catalogue projection, normally event-fed.
        foreach (Product product in dataset.Products)
        {
            orderDb.Set<Locora.Order.Domain.Entities.CatalogProduct>().Add(
                new Locora.Order.Domain.Entities.CatalogProduct(
                    product.Id, product.StoreId, product.Name, product.Price, product.IsAvailable, product.CreatedAt));
        }

        foreach (var (order, store, delivery) in dataset.Orders)
        {
            orderDb.Orders.Add(order);

            // Delivery reads are scoped through this projection, normally event-fed.
            deliveryDb.Set<Locora.Delivery.Domain.Entities.OwnedOrder>().Add(
                new Locora.Delivery.Domain.Entities.OwnedOrder(order.Id, order.CustomerId));

            if (delivery is not null)
            {
                deliveryDb.Deliveries.Add(delivery);
            }
        }

        foreach (var courier in dataset.Couriers)
        {
            deliveryDb.Couriers.Add(courier);
        }

        await deliveryDb.SaveChangesAsync();

        await merchantDb.SaveChangesAsync();
        await catalogDb.SaveChangesAsync();
        await orderDb.SaveChangesAsync();
        await deliveryDb.SaveChangesAsync();

        Console.WriteLine(
            $"Seeded {dataset.Merchants.Count} merchants, {dataset.Products.Count} products, {dataset.Orders.Count} orders.");

        return 0;
    }

    private static string Connection(IConfiguration configuration, string name) =>
        configuration.GetConnectionString(name)
        ?? throw new InvalidOperationException($"Connection string '{name}' is not configured.");

    /// <summary>
    /// The password every seeded development account signs in with: Locora123!
    /// The merchant/courier ids match the subjects the dataset assigns to their profiles.
    /// </summary>
    private static async Task SeedAccountsAsync(IdentityDbContext identityDb)
    {
        var hasher = new PasswordHasher();
        string passwordHash = hasher.Hash("Locora123!");
        var clock = new DevelopmentClock();

        (Guid Id, string Email, string Role, string DisplayName)[] accounts =
        [
            (Guid.Parse("99999999-9999-9999-9999-999999999999"), "admin@locora.dev", "admin", "Locora Admin"),
            (Guid.Parse(SeedData.DevelopmentMerchantOwner), "merchant@locora.dev", "merchant", "Demo Merchant"),
            (Guid.Parse(SeedData.DevelopmentCourierUser), "courier@locora.dev", "courier", "Demo Courier"),
            (Guid.Parse("33333333-3333-3333-3333-333333333333"), "customer@locora.dev", "customer", "Demo Customer"),
        ];

        int created = 0;

        foreach (var (id, email, role, displayName) in accounts)
        {
            string normalized = User.NormalizeEmail(email);

            if (await identityDb.Users.AnyAsync(user => user.Email == normalized))
            {
                continue;
            }

            identityDb.Users.Add(User.Create(id, normalized, passwordHash, displayName, role, clock));
            created++;
        }

        if (created > 0)
        {
            await identityDb.SaveChangesAsync();
        }

        Console.WriteLine($"Seeded {created} identity accounts (existing ones left untouched).");
    }

    private static async Task ResetAsync(
        MerchantDbContext merchantDb,
        CatalogDbContext catalogDb,
        OrderDbContext orderDb,
        DeliveryDbContext deliveryDb)
    {
        await deliveryDb.Database.ExecuteSqlRawAsync("TRUNCATE TABLE deliveries CASCADE");
        await deliveryDb.Database.ExecuteSqlRawAsync("TRUNCATE TABLE couriers CASCADE");
        await deliveryDb.Database.ExecuteSqlRawAsync("TRUNCATE TABLE owned_orders CASCADE");
        await orderDb.Database.ExecuteSqlRawAsync("TRUNCATE TABLE order_items, orders, carts, cart_items CASCADE");
        await orderDb.Database.ExecuteSqlRawAsync("TRUNCATE TABLE catalog_products, owned_stores CASCADE");
        await catalogDb.Database.ExecuteSqlRawAsync("TRUNCATE TABLE products, categories, owned_stores CASCADE");
        await merchantDb.Database.ExecuteSqlRawAsync("TRUNCATE TABLE stores, merchants CASCADE");

        Console.WriteLine("Cleared previously seeded data.");
    }
}
