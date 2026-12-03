using Locora.Catalog.Application.Abstractions;
using Locora.Catalog.Infrastructure.Persistence.Repositories;
using Locora.SharedKernel.Abstractions.Persistence;
using Locora.BuildingBlocks.Messaging;
using Locora.BuildingBlocks.Messaging.DomainEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Locora.Catalog.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("CatalogDb")
            ?? throw new InvalidOperationException("Connection string 'CatalogDb' is not configured.");

        services.AddScoped<DomainEventSaveInterceptor>();

        services.AddDbContext<CatalogDbContext>((serviceProvider, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(CatalogDbContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure();
            });

            options.AddInterceptors(serviceProvider.GetRequiredService<DomainEventSaveInterceptor>());
        });

        services.AddScoped<DbContext>(provider => provider.GetRequiredService<CatalogDbContext>());

        services.AddMessagingPublishing(configuration);
        services.AddMessagingConsuming(configuration);

        services.AddScoped<IUnitOfWork, Persistence.UnitOfWork>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();

        services.AddScoped<IStoreOwnershipValidator, Ownership.StoreOwnershipValidator>();

        services.AddScoped<Messaging.CatalogStoreOwnershipConsumer>();
        services.AddHostedService<Messaging.CatalogStoreOwnershipWorker>();

        return services;
    }
}
