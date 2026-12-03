using Locora.BuildingBlocks.Messaging.Tracing;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Locora.Delivery.API.Extensions;

internal static class ObservabilityExtensions
{
    internal static IServiceCollection AddLocoraObservability(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string serviceName = configuration["OpenTelemetry:ServiceName"] ?? "locora-delivery";
        string? endpoint = configuration["OpenTelemetry:Endpoint"];

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddSource(MessagingTracing.SourceName);

                if (!string.IsNullOrWhiteSpace(endpoint))
                {
                    tracing.AddOtlpExporter(options => options.Endpoint = new Uri(endpoint));
                }
            });

        return services;
    }
}
