using System.Threading.RateLimiting;

namespace Locora.ApiGateway.Extensions;

internal static class RateLimitingExtensions
{
    // Generous for a storefront deployment: a single client fires dozens of calls per
    // page load, so the limiter only trips under sustained abuse, not normal traffic.
    private const int RequestsPerWindow = 300;
    private const int WindowSeconds = 60;

    internal static IServiceCollection AddGatewayRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = RequestsPerWindow,
                        Window = TimeSpan.FromSeconds(WindowSeconds),
                        QueueLimit = 0,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    }));
        });

        return services;
    }
}
