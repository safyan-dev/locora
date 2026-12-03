using Locora.Merchant.Application.Abstractions;
using Locora.Merchant.Infrastructure.Persistence.Repositories;
using Locora.SharedKernel.Abstractions.Persistence;
using Locora.BuildingBlocks.Messaging;
using Locora.BuildingBlocks.Messaging.DomainEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Locora.Merchant.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("MerchantDb")
            ?? throw new InvalidOperationException("Connection string 'MerchantDb' is not configured.");

        services.AddScoped<DomainEventSaveInterceptor>();

        services.AddDbContext<MerchantDbContext>((serviceProvider, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(MerchantDbContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure();
            });

            options.AddInterceptors(serviceProvider.GetRequiredService<DomainEventSaveInterceptor>());
        });

        services.AddScoped<DbContext>(provider => provider.GetRequiredService<MerchantDbContext>());

        services.AddMessagingPublishing(configuration);

        services.AddScoped<IUnitOfWork, Persistence.UnitOfWork>();
        services.AddScoped<IMerchantRepository, MerchantRepository>();
        services.AddScoped<IStoreRepository, StoreRepository>();

        return services;
    }
}
