using RabbitMQ.Client;

namespace Locora.Merchant.API.Extensions;

internal static class HealthCheckExtensions
{
    internal static IServiceCollection AddLocoraHealthChecks(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("MerchantDb")
            ?? throw new InvalidOperationException("Connection string 'MerchantDb' is not configured.");
        string rabbitConnectionString = configuration.GetConnectionString("RabbitMq")
            ?? throw new InvalidOperationException("Connection string 'RabbitMq' is not configured.");

        services.AddSingleton(_ => CreateRabbitConnection(rabbitConnectionString));

        services.AddHealthChecks()
            .AddNpgSql(connectionString, name: "postgres", tags: ["ready"])
            .AddRabbitMQ(
                serviceProvider => serviceProvider.GetRequiredService<IConnection>(),
                name: "rabbitmq",
                tags: ["ready"]);

        return services;
    }

    internal static void MapLocoraHealthChecks(this WebApplication app)
    {
        // Served at the root for container probes and under the gateway prefix for
        // end-to-end routing verification.
        app.MapHealthChecks("/health");
        app.MapHealthChecks("/api/merchants/health");

        var readyOptions = new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready"),
        };

        app.MapHealthChecks("/health/ready", readyOptions);
        app.MapHealthChecks("/api/merchants/health/ready", readyOptions);
    }

    private static IConnection CreateRabbitConnection(string connectionString)
    {
        var factory = new ConnectionFactory { Uri = new Uri(connectionString) };
        return factory.CreateConnectionAsync().GetAwaiter().GetResult();
    }
}
