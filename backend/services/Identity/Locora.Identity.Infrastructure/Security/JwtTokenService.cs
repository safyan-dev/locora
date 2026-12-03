using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Locora.Identity.Application.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Locora.Identity.Infrastructure.Security;

/// <summary>HS256 JWT issuance from the shared <c>Jwt</c> configuration section.</summary>
public sealed class JwtTokenService(IConfiguration configuration) : ITokenService
{
    public IssuedToken Issue(string subject, IReadOnlyCollection<string> roles, string? email = null, TimeSpan? lifetime = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentNullException.ThrowIfNull(roles);

        string issuer = configuration["Jwt:Issuer"] ?? "locora";
        string audience = configuration["Jwt:Audience"] ?? "locora-api";
        string signingKey = configuration["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("Jwt:SigningKey is not configured.");

        int minutes = (int)Math.Clamp(
            lifetime?.TotalMinutes ?? configuration.GetValue("Jwt:ExpiresInMinutes", 60),
            1,
            1440);

        DateTime now = DateTime.UtcNow;

        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Sub, subject),
            new(ClaimTypes.NameIdentifier, subject),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        ];

        if (!string.IsNullOrWhiteSpace(email))
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Email, email));
        }

        foreach (string role in roles)
        {
            claims.Add(new Claim("role", role));
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: now,
            expires: now.AddMinutes(minutes),
            signingCredentials: credentials);

        return new IssuedToken(
            new JwtSecurityTokenHandler().WriteToken(token),
            "Bearer",
            (int)TimeSpan.FromMinutes(minutes).TotalSeconds);
    }
}
