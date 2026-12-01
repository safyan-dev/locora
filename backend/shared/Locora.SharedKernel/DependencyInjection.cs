using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Time;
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

        return services;
    }
}
