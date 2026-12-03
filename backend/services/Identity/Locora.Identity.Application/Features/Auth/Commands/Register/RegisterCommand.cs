using FluentValidation;
using Locora.Identity.Application.Abstractions;
using Locora.Identity.Application.Features.Auth.Dtos;
using Locora.Identity.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Results;

namespace Locora.Identity.Application.Features.Auth.Commands.Register;

public sealed record RegisterCommand(string Email, string Password, string? DisplayName, string Role)
    : ICommand<AuthResponseDto>;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
        RuleFor(x => x.DisplayName).MaximumLength(80);
        RuleFor(x => x.Role)
            .Must(User.IsKnownRole)
            .WithMessage("Role must be one of: customer, merchant, courier, admin.");
    }
}

public sealed class RegisterCommandHandler(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenService tokens,
    IDateTimeProvider timeProvider,
    IValidator<RegisterCommand> validator)
    : ICommandHandler<RegisterCommand, AuthResponseDto>
{
    public async Task<Result<AuthResponseDto>> HandleAsync(
        RegisterCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        string email = User.NormalizeEmail(command.Email);

        if (await users.GetByEmailAsync(email, cancellationToken) is not null)
        {
            return Result.Failure<AuthResponseDto>(
                Error.Conflict("auth.email_taken", "An account with this email already exists."));
        }

        var user = User.Create(email, passwordHasher.Hash(command.Password), command.DisplayName, command.Role, timeProvider);
        users.Add(user);

        IssuedToken token = tokens.Issue(user.Id.ToString(), [user.Role], user.Email);

        return new AuthResponseDto(
            token.AccessToken,
            token.TokenType,
            token.ExpiresInSeconds,
            user.Id,
            user.Email,
            [user.Role]);
    }
}
