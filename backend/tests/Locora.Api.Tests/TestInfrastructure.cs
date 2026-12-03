using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Locora.BuildingBlocks.Messaging.DomainEvents;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Locora.Api.Tests;

internal static class Roles
{
    internal const string Customer = "customer";
    internal const string Merchant = "merchant";
    internal const string Courier = "courier";
    internal const string Admin = "admin";
}

/// <summary>
/// One set of sign-in details shared by every API host: the issuer, audience and key the
/// services validate. A token minted here is accepted by all of them.
/// </summary>
internal static class TestAuth
{
    internal const string Issuer = "locora";
    internal const string Audience = "locora-api";
    internal const string SigningKey = "locora-development-signing-key-change-me-please";

    internal static readonly Guid MerchantUser = Guid.Parse("11111111-1111-1111-1111-111111111111");
    internal static readonly Guid CustomerUser = Guid.Parse("33333333-3333-3333-3333-333333333333");
    internal static readonly Guid CourierUser = Guid.Parse("44444444-4444-4444-4444-444444444444");
    internal static readonly Guid AdminUser = Guid.Parse("55555555-5555-5555-5555-555555555555");

    internal static string CreateToken(Guid subject, params string[] roles)
    {
        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Sub, subject.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        ];

        foreach (string role in roles)
        {
            claims.Add(new Claim("role", role));
        }

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    internal static void Authenticate(this HttpClient client, Guid subject, params string[] roles) =>
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CreateToken(subject, roles));
}

/// <summary>
/// Boots a service host in-process against an isolated in-memory database, so endpoint
/// tests need no containers and cannot interfere with one another.
/// </summary>
public class ApiFactory<TProgram, TContext> : WebApplicationFactory<TProgram>
    where TProgram : class
    where TContext : DbContext
{
    private readonly string _databaseName = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseEnvironment("Development");
        builder.UseSetting("Jwt:SigningKey", TestAuth.SigningKey);
        builder.UseSetting("Jwt:Issuer", TestAuth.Issuer);
        builder.UseSetting("Jwt:Audience", TestAuth.Audience);

        builder.ConfigureServices(services =>
        {
            // Remove the service's own provider registration before substituting
            // in-memory, otherwise two providers end up in the container.
            services.RemoveAllOfType<DbContextOptions<TContext>>();
            services.RemoveAllOfType<DbContextOptions>();
            services.RemoveAllOfType<TContext>();

            List<ServiceDescriptor> descriptors = [.. services
                .Where(descriptor =>
                    (descriptor.ServiceType.FullName ?? string.Empty)
                        .Contains("EntityFrameworkCore", StringComparison.Ordinal)
                    && descriptor.ServiceType.IsGenericType
                    && descriptor.ServiceType.Name.Contains("IDbContextOptionsConfiguration", StringComparison.Ordinal))];

            foreach (ServiceDescriptor descriptor in descriptors)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<TContext>((serviceProvider, options) =>
            {
                options.UseInMemoryDatabase(_databaseName);

                // The real registration attaches the domain-event interceptor; re-attach it so
                // domain events dispatch and outbox rows commit with the business change.
                // Services without messaging (Identity) register no interceptor at all.
                DomainEventSaveInterceptor? interceptor =
                    serviceProvider.GetService<DomainEventSaveInterceptor>();

                if (interceptor is not null)
                {
                    options.AddInterceptors(interceptor);
                }
            });

            if (!RunConsumers)
            {
                // End-to-end tests enable the host's event consumers; every other host stays
                // broker-independent, so queue deliveries cannot be split between the parallel
                // test hosts that share the durable RabbitMQ queues.
                List<ServiceDescriptor> consumerWorkers = [.. services.Where(descriptor =>
                    DerivesFromConsumerHostedService(descriptor.ImplementationType))];

                foreach (ServiceDescriptor descriptor in consumerWorkers)
                {
                    services.Remove(descriptor);
                }
            }
        });
    }

    /// <summary>Whether the host's event consumers run. End-to-end tests enable them.</summary>
    protected virtual bool RunConsumers => false;

    private static bool DerivesFromConsumerHostedService(Type? type)
    {
        for (Type? current = type; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType
                && current.GetGenericTypeDefinition().Name.StartsWith("ConsumerHostedService`", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    internal HttpClient CreateClient(Guid subject, params string[] roles)
    {
        HttpClient client = CreateClient();
        client.Authenticate(subject, roles);
        return client;
    }

    internal async Task SeedAsync(Func<TContext, Task> seed)
    {
        ArgumentNullException.ThrowIfNull(seed);

        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        TContext context = scope.ServiceProvider.GetRequiredService<TContext>();
        await seed(context);
        await context.SaveChangesAsync();
    }
}

internal static class TestServiceRemoval
{
    internal static void RemoveAllOfType<TService>(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        foreach (ServiceDescriptor descriptor in services.Where(d => d.ServiceType == typeof(TService)).ToList())
        {
            services.Remove(descriptor);
        }
    }
}

internal sealed class TestClock : SharedKernel.Abstractions.Time.IDateTimeProvider
{
    public DateTimeOffset UtcNow { get; } = new(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);
}
