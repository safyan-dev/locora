
using Locora.BuildingBlocks.Messaging;
using Locora.Order.Application.Abstractions;
using Locora.Order.Infrastructure.Persistence.Repositories;
using Locora.SharedKernel.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Locora.Order.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("OrderDb")
            ?? throw new InvalidOperationException("Connection string 'OrderDb' is not configured.");

        services.AddScoped<BuildingBlocks.Messaging.DomainEvents.DomainEventSaveInterceptor>();

        services.AddDbContext<OrderDbContext>((serviceProvider, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(OrderDbContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure();
            });

            // Drains domain events into the outbox inside the same transaction.
            options.AddInterceptors(serviceProvider.GetRequiredService<BuildingBlocks.Messaging.DomainEvents.DomainEventSaveInterceptor>());
        });

        services.AddScoped<DbContext>(provider => provider.GetRequiredService<OrderDbContext>());
        services.AddScoped<IUnitOfWork, Persistence.UnitOfWork>();
        services.AddMessagingConsuming(configuration);

        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<ICartRepository, CartRepository>();

        services.AddScoped<IProductCatalog, Products.ProductCatalog>();
        services.AddScoped<IStoreOwnershipValidator, Ownership.StoreOwnershipValidator>();
        services.AddScoped<IDeliveryFeePolicy, Pricing.ConfiguredDeliveryFeePolicy>();

        services.AddScoped<Messaging.OrderCatalogProductConsumer>();
        services.AddHostedService<Messaging.OrderCatalogProductWorker>();

        services.AddScoped<Messaging.OrderStoreOwnershipConsumer>();
        services.AddHostedService<Messaging.OrderStoreOwnershipWorker>();

        services.AddScoped<Messaging.LoggingExternalIntegrationAdapter>();
        services.AddScoped<Messaging.ExternalIntegrationConsumer>();
        services.AddHostedService<Messaging.ExternalIntegrationWorker>();

        return services;
    }
}
