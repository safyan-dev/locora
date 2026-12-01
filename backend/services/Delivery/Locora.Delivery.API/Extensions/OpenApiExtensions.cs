using Microsoft.OpenApi;

namespace Locora.Delivery.API.Extensions;

internal static class OpenApiExtensions
{
    internal static IServiceCollection AddLocoraOpenApi(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Locora Delivery API",
                Version = "v1",
                Description = "Locora delivery service.",
            });

        });

        return services;
    }
}
