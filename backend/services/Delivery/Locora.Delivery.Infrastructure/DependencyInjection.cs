using Locora.BuildingBlocks.Messaging;
using Locora.BuildingBlocks.Messaging.DomainEvents;
using Locora.Delivery.Application.Abstractions;
using Locora.Delivery.Infrastructure.Messaging;
using Locora.Delivery.Infrastructure.Persistence.Repositories;
using Locora.SharedKernel.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Locora.Delivery.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("DeliveryDb")
            ?? throw new InvalidOperationException("Connection string 'DeliveryDb' is not configured.");

        services.AddScoped<DomainEventSaveInterceptor>();

        services.AddDbContext<DeliveryDbContext>((serviceProvider, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(DeliveryDbContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure();
            });

            options.AddInterceptors(serviceProvider.GetRequiredService<DomainEventSaveInterceptor>());
        });

        services.AddScoped<DbContext>(provider => provider.GetRequiredService<DeliveryDbContext>());

        services.AddMessagingConsuming(configuration);
        services.AddMessagingPublishing(configuration);

        services.AddScoped<IUnitOfWork, Persistence.UnitOfWork>();
        services.AddScoped<ICourierRepository, CourierRepository>();
        services.AddScoped<IDeliveryRepository, DeliveryRepository>();
        services.AddScoped<IOrderOwnershipValidator, Ownership.OrderOwnershipValidator>();

        services.AddScoped<DeliveryOrderPlacedConsumer>();
        services.AddScoped<DeliveryOrderReadyConsumer>();
        services.AddHostedService<DeliveryOrderPlacedWorker>();
        services.AddHostedService<DeliveryOrderReadyWorker>();

        services.AddScoped<DeliveryStoreAddressConsumer>();
        services.AddHostedService<DeliveryStoreAddressWorker>();

        return services;
    }
}
