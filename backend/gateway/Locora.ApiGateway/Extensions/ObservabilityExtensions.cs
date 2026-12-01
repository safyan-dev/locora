using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Locora.ApiGateway.Extensions;

internal static class ObservabilityExtensions
{
    internal static IServiceCollection AddGatewayObservability(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string serviceName = configuration["OpenTelemetry:ServiceName"] ?? "locora-gateway";
        string? endpoint = configuration["OpenTelemetry:Endpoint"];

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();

                if (!string.IsNullOrWhiteSpace(endpoint))
                {
                    tracing.AddOtlpExporter(options => options.Endpoint = new Uri(endpoint));
                }
            });

        return services;
    }
}
