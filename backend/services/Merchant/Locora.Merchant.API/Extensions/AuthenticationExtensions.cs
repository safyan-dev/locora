using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Locora.Merchant.API.Extensions;

internal static class AuthenticationExtensions
{
    internal const string CustomerPolicy = "Customer";
    internal const string MerchantPolicy = "Merchant";
    internal const string CourierPolicy = "Courier";
    internal const string AdminPolicy = "Admin";

    /// <summary>Store staff that manages catalogs and stores: the merchant owner or an admin.</summary>
    internal const string MerchantOrAdminPolicy = "MerchantOrAdmin";

    internal static IServiceCollection AddLocoraSecurity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string issuer = configuration["Jwt:Issuer"] ?? "locora";
        string audience = configuration["Jwt:Audience"] ?? "locora-api";
        string signingKey = configuration["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("Jwt:SigningKey is not configured.");

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Keep claim names as issued ('sub', 'role') instead of the legacy
                // XML-schema URIs, so policies and ICurrentUser read them directly.
                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = issuer,
                    ValidateAudience = true,
                    ValidAudience = audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    RoleClaimType = "role",
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(CustomerPolicy, policy => policy.RequireRole("customer"))
            .AddPolicy(MerchantPolicy, policy => policy.RequireRole("merchant"))
            .AddPolicy(CourierPolicy, policy => policy.RequireRole("courier"))
            .AddPolicy(AdminPolicy, policy => policy.RequireRole("admin"))
            .AddPolicy(MerchantOrAdminPolicy, policy => policy.RequireRole("merchant", "admin"));

        services.AddHttpContextAccessor();
        services.AddScoped<SharedKernel.Abstractions.Security.ICurrentUser, CurrentUser>();

        return services;
    }
}
