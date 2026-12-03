using Locora.Identity.Application.Abstractions;
using Locora.SharedKernel.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Locora.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("IdentityDb")
            ?? throw new InvalidOperationException("Connection string 'IdentityDb' is not configured.");

        services.AddDbContext<IdentityDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(IdentityDbContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure();
            }));

        services.AddScoped<IUnitOfWork, Persistence.UnitOfWork>();
        services.AddScoped<IUserRepository, Persistence.Repositories.UserRepository>();
        services.AddSingleton<IPasswordHasher, Security.PasswordHasher>();
        services.AddSingleton<ITokenService, Security.JwtTokenService>();

        return services;
    }
}
