using FluentValidation;
using Locora.SharedKernel;
using Microsoft.Extensions.DependencyInjection;

namespace Locora.Catalog.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(ApplicationAssemblyMarker.Assembly, includeInternalTypes: true);
        services.AddCommandAndQueryHandlers(ApplicationAssemblyMarker.Assembly);
        services.AddDomainEventHandlers(ApplicationAssemblyMarker.Assembly);

        // The concrete validator lives in Infrastructure: it reads the local store
        // projection with configuration as fallback.
        services.AddSharedKernel();

        return services;
    }
}
