using System.Reflection;
using Locora.SharedKernel.Abstractions.CQRS;
using Microsoft.Extensions.DependencyInjection;

namespace Locora.SharedKernel;

public static class HandlerRegistration
{
    /// <summary>
    /// Registers every closed <see cref="ICommandHandler{TCommand}"/>,
    /// <see cref="ICommandHandler{TCommand,TResult}"/> and
    /// <see cref="IQueryHandler{TQuery,TResult}"/> implementation found in the assembly.
    /// </summary>
    public static IServiceCollection AddCommandAndQueryHandlers(
        this IServiceCollection services,
        Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assembly);

        Type[] handlerInterfaces =
        [
            typeof(ICommandHandler<>),
            typeof(ICommandHandler<,>),
            typeof(IQueryHandler<,>),
        ];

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
                if (!serviceType.IsGenericType)
                {
                    continue;
                }

                if (handlerInterfaces.Contains(serviceType.GetGenericTypeDefinition()))
                {
                    services.AddScoped(serviceType, implementation);
                }
            }
        }

        return services;
    }
}
