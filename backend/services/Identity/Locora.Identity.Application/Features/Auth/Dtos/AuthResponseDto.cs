namespace Locora.Identity.Application.Features.Auth.Dtos;

public sealed record AuthResponseDto(
    string AccessToken,
    string TokenType,
    int ExpiresInSeconds,
    Guid UserId,
    string Email,
    IReadOnlyList<string> Roles);
