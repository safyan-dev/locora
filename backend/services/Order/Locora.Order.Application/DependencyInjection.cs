using FluentValidation;
using Locora.Order.Application.Abstractions;
using Locora.Order.Application.Orders;
using Locora.SharedKernel;
using Microsoft.Extensions.DependencyInjection;

namespace Locora.Order.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(ApplicationAssemblyMarker.Assembly, includeInternalTypes: true);
        services.AddCommandAndQueryHandlers(ApplicationAssemblyMarker.Assembly);
        services.AddDomainEventHandlers(ApplicationAssemblyMarker.Assembly);

        // IProductCatalog and IStoreOwnershipValidator resolve to the Infrastructure
        // implementations backed by local projections.
        services.AddScoped<IOrderNumberGenerator, SequentialOrderNumberGenerator>();

        services.AddSharedKernel();

        return services;
    }
}
