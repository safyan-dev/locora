using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace Locora.Identity.API.Controllers;

/// <summary>
/// Issues development JWTs so the platform can be exercised locally without a real
/// identity provider. Mapped only when the host runs in the Development environment.
/// </summary>
[ApiController]
[Route("api/identity/dev")]
public sealed class DevTokenController(IConfiguration configuration, IHostEnvironment environment) : ControllerBase
{
    public sealed record DevTokenRequest(string Subject, string[] Roles, int ExpiresInMinutes = 60);

    public sealed record DevTokenResponse(string AccessToken, string TokenType, int ExpiresInSeconds);

    [HttpPost("token")]
    [ProducesResponseType(typeof(DevTokenResponse), StatusCodes.Status200OK)]
    public IActionResult CreateToken([FromBody] DevTokenRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Subject))
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "subject_required");
        }

        string issuer = configuration["Jwt:Issuer"] ?? "locora";
        string audience = configuration["Jwt:Audience"] ?? "locora-api";
        string signingKey = configuration["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("Jwt:SigningKey is not configured.");

        DateTime now = DateTime.UtcNow;
        int minutes = Math.Clamp(request.ExpiresInMinutes, 1, 1440);

        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Sub, request.Subject),
            new(ClaimTypes.NameIdentifier, request.Subject),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        ];

        foreach (string role in request.Roles ?? [])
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

        string accessToken = new JwtSecurityTokenHandler().WriteToken(token);

        return Ok(new DevTokenResponse(accessToken, "Bearer", minutes * 60));
    }
}
