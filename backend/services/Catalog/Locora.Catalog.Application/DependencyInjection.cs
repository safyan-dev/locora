using FluentValidation;
using Locora.Catalog.Application.Abstractions;
using Locora.Catalog.Application.Ownership;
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

        // Store ownership lives in the Merchant service. Until cross-service lookup exists,
        // this configuration-backed implementation answers ownership checks.
        services.AddScoped<IStoreOwnershipValidator, ConfiguredStoreOwnershipValidator>();

        services.AddSharedKernel();

        return services;
    }
}
