using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Locora.Identity.API.Extensions;

internal static class AuthenticationExtensions
{
    internal static IServiceCollection AddLocoraJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string issuer = configuration["Jwt:Issuer"] ?? "locora";
        string audience = configuration["Jwt:Audience"] ?? "locora-api";
        string? signingKey = configuration["Jwt:SigningKey"];

        if (string.IsNullOrWhiteSpace(signingKey))
        {
            throw new InvalidOperationException("Jwt:SigningKey is not configured.");
        }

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
                };
            });

        services.AddAuthorization();

        return services;
    }
}
