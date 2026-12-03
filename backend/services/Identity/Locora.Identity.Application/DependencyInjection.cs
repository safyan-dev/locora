using FluentValidation;
using Locora.SharedKernel;
using Microsoft.Extensions.DependencyInjection;

namespace Locora.Identity.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(ApplicationAssemblyMarker.Assembly, includeInternalTypes: true);
        services.AddCommandAndQueryHandlers(ApplicationAssemblyMarker.Assembly);
        services.AddSharedKernel();

        return services;
    }
}
