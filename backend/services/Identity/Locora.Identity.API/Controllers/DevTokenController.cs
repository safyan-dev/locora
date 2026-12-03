using Locora.Identity.Application.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace Locora.Identity.API.Controllers;

/// <summary>
/// Issues development JWTs so the platform can be exercised locally without a real
/// identity provider. Mapped only when the host runs in the Development environment.
/// </summary>
[ApiController]
[Route("api/identity/dev")]
public sealed class DevTokenController(ITokenService tokens, IHostEnvironment environment) : ControllerBase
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

        IssuedToken token = tokens.Issue(
            request.Subject,
            request.Roles,
            lifetime: TimeSpan.FromMinutes(Math.Clamp(request.ExpiresInMinutes, 1, 1440)));

        return Ok(new DevTokenResponse(token.AccessToken, token.TokenType, token.ExpiresInSeconds));
    }
}
