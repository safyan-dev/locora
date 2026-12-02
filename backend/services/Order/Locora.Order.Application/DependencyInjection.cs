using FluentValidation;
using Locora.Order.Application.Abstractions;
using Locora.Order.Application.Orders;
using Locora.Order.Application.Products;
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

        services.AddScoped<IProductCatalog, ConfiguredProductCatalog>();
        services.AddScoped<IStoreOwnershipValidator, Ownership.ConfiguredStoreOwnershipValidator>();
        services.AddScoped<IOrderNumberGenerator, SequentialOrderNumberGenerator>();

        services.AddSharedKernel();

        return services;
    }
}
