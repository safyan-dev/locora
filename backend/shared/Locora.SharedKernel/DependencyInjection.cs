using Locora.SharedKernel.Abstractions.Correlation;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.DomainEvents;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Correlation;
using Locora.SharedKernel.CQRS;
using Locora.SharedKernel.Time;
using Microsoft.Extensions.DependencyInjection;

namespace Locora.SharedKernel;

public static class DependencyInjection
{
    public static IServiceCollection AddSharedKernel(this IServiceCollection services)
    {
        services.AddScoped<IDispatcher, Dispatcher>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<ICorrelationContext, AmbientCorrelationContext>();

        return services;
    }

    /// <summary>
    /// Registers every closed <see cref="IDomainEventHandler{TDomainEvent}"/> in the assembly.
    /// </summary>
    public static IServiceCollection AddDomainEventHandlers(
        this IServiceCollection services,
        System.Reflection.Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assembly);

        Type handlerInterface = typeof(IDomainEventHandler<>);

        foreach (Type implementation in assembly.GetTypes())
        {
            if (implementation.IsAbstract
                || implementation.IsInterface
                || implementation.IsGenericTypeDefinition)
            {
                continue;
            }

            foreach (Type serviceType in implementation.GetInterfaces())
            {
                if (serviceType.IsGenericType
                    && serviceType.GetGenericTypeDefinition() == handlerInterface)
                {
                    services.AddScoped(serviceType, implementation);
                }
            }
        }

        return services;
    }
}
