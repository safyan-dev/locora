using Microsoft.OpenApi;

namespace Locora.Merchant.API.Extensions;

internal static class OpenApiExtensions
{
    internal static IServiceCollection AddLocoraOpenApi(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Locora Merchant API",
                Version = "v1",
                Description = "Locora merchant service.",
            });

        });

        return services;
    }
}
