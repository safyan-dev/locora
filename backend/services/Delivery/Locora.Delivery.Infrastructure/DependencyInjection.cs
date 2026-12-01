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

        services.AddDbContext<DeliveryDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(DeliveryDbContext).Assembly.FullName)));

        services.AddScoped<IUnitOfWork, Persistence.UnitOfWork>();

        return services;
    }
}
