using Locora.Identity.API.Extensions;
using Locora.Identity.Application.Features.Auth.Commands.Login;
using Locora.Identity.Application.Features.Auth.Commands.Register;
using Locora.Identity.Application.Features.Auth.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Locora.Identity.API.Controllers;

[ApiController]
[Route("api/identity/auth")]
public sealed class AuthController(IDispatcher dispatcher) : ControllerBase
{
    public sealed record RegisterRequest(string Email, string Password, string? DisplayName = null, string Role = "customer");

    public sealed record LoginRequest(string Email, string Password);

    /// <summary>Creates an account and signs the caller in with a fresh token.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<AuthResponseDto> result = await dispatcher.SendAsync(
            new RegisterCommand(request.Email, request.Password, request.DisplayName, request.Role),
            cancellationToken);

        return result.ToActionResult();
    }

    /// <summary>Exchanges an email and password for a signed access token.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<AuthResponseDto> result = await dispatcher.SendAsync(
            new LoginCommand(request.Email, request.Password),
            cancellationToken);

        return result.ToActionResult();
    }

    /// <summary>
    /// Signs the caller out. Access tokens are self-contained JWTs, so the server keeps no
    /// session to destroy; clients complete sign-out by discarding the token.
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Logout() => NoContent();
}
