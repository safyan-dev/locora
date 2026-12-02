using Locora.Catalog.Domain.Entities;
using Locora.Catalog.Infrastructure;
using Locora.Delivery.Infrastructure;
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

        builder.Services.AddDbContext<MerchantDbContext>(options => options.UseNpgsql(merchantConnection));
        builder.Services.AddDbContext<CatalogDbContext>(options => options.UseNpgsql(catalogConnection));
        builder.Services.AddDbContext<OrderDbContext>(options => options.UseNpgsql(orderConnection));
        builder.Services.AddDbContext<DeliveryDbContext>(options => options.UseNpgsql(deliveryConnection));

        var provider = builder.Build().Services;
        await using AsyncServiceScope scope = provider.CreateAsyncScope();

        var merchantDb = scope.ServiceProvider.GetRequiredService<MerchantDbContext>();
        var catalogDb = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var orderDb = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var deliveryDb = scope.ServiceProvider.GetRequiredService<DeliveryDbContext>();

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
            // directly so the seeded stores are manageable straight away.
            foreach (var store in stores)
            {
                catalogDb.Set<OwnedStore>().Add(new OwnedStore(store.Id, merchant.OwnerId));
                orderDb.Set<Locora.Order.Domain.Entities.OwnedStore>().Add(
                    new Locora.Order.Domain.Entities.OwnedStore(store.Id, merchant.OwnerId));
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

    private static async Task ResetAsync(
        MerchantDbContext merchantDb,
        CatalogDbContext catalogDb,
        OrderDbContext orderDb,
        DeliveryDbContext deliveryDb)
    {
        await deliveryDb.Database.ExecuteSqlRawAsync("TRUNCATE TABLE deliveries CASCADE");
        await deliveryDb.Database.ExecuteSqlRawAsync("TRUNCATE TABLE couriers CASCADE");
        await orderDb.Database.ExecuteSqlRawAsync("TRUNCATE TABLE order_items, orders, carts, cart_items CASCADE");
        await orderDb.Database.ExecuteSqlRawAsync("TRUNCATE TABLE catalog_products, owned_stores CASCADE");
        await catalogDb.Database.ExecuteSqlRawAsync("TRUNCATE TABLE products, categories, owned_stores CASCADE");
        await merchantDb.Database.ExecuteSqlRawAsync("TRUNCATE TABLE stores, merchants CASCADE");

        Console.WriteLine("Cleared previously seeded data.");
    }
}
