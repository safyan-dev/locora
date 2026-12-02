using Locora.BuildingBlocks.Messaging.Abstractions;
using Locora.BuildingBlocks.Messaging.Inbox;
using Locora.BuildingBlocks.Messaging.Outbox;
using Locora.BuildingBlocks.Messaging.RabbitMQ;
using Locora.BuildingBlocks.Messaging.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Locora.BuildingBlocks.Messaging;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the transport, serializer, outbox writing and the outbox publisher worker.
    /// Call from a service that publishes integration events.
    /// </summary>
    public static IServiceCollection AddMessagingPublishing(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMessagingCore(configuration);

        services.AddScoped<IOutboxWriter, OutboxWriter>();
        services.AddHostedService<OutboxPublisherWorker>();

        return services;
    }

    /// <summary>
    /// Registers the transport and inbox idempotency guard. Call from a service that
    /// consumes integration events.
    /// </summary>
    public static IServiceCollection AddMessagingConsuming(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMessagingCore(configuration);
        services.AddScoped<InboxGuard>();

        return services;
    }

    private static void AddMessagingCore(this IServiceCollection services, IConfiguration configuration)
    {
        IConfigurationSection section = configuration.GetSection("RabbitMq");

        RabbitMqOptions options = new()
        {
            ConnectionString = configuration.GetConnectionString("RabbitMq") ?? section["ConnectionString"] ?? "amqp://guest:guest@localhost:5672",
            Exchange = section["Exchange"] ?? "local-commerce.events",
            PrefetchCount = ushort.TryParse(section["PrefetchCount"], out ushort prefetch) ? prefetch : (ushort)10,
            RetryLimit = int.TryParse(section["RetryLimit"], out int retries) ? retries : 5,
        };

        services.AddSingleton(options);
        services.AddSingleton<IEventSerializer, JsonEventSerializer>();
        services.AddSingleton<RabbitMqConnectionManager>();
        services.AddSingleton<IEventBus, RabbitMqEventBus>();
    }
}
