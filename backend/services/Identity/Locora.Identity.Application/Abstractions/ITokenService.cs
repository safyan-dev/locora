namespace Locora.Identity.Application.Abstractions;

public sealed record IssuedToken(string AccessToken, string TokenType, int ExpiresInSeconds);

/// <summary>
/// Mints the signed JWTs every service validates. Single source of truth for the claim
/// shape: <c>sub</c>, <c>jti</c>, one <c>role</c> claim per role, plus the legacy
/// <c>nameidentifier</c>/<c>ClaimTypes.Role</c> twins older readers rely on.
/// </summary>
public interface ITokenService
{
    IssuedToken Issue(string subject, IReadOnlyCollection<string> roles, string? email = null, TimeSpan? lifetime = null);
}
