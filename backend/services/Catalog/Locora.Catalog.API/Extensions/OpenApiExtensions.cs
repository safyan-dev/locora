using Microsoft.OpenApi;

namespace Locora.Catalog.API.Extensions;

internal static class OpenApiExtensions
{
    internal static IServiceCollection AddLocoraOpenApi(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Locora Catalog API",
                Version = "v1",
                Description = "Locora catalog service.",
            });

        });

        return services;
    }
}
