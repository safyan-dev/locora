using Microsoft.OpenApi;

namespace Locora.Order.API.Extensions;

internal static class OpenApiExtensions
{
    internal static IServiceCollection AddLocoraOpenApi(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Locora Order API",
                Version = "v1",
                Description = "Locora order service.",
            });

        });

        return services;
    }
}
