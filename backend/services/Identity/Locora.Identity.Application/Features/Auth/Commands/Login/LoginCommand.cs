using FluentValidation;
using Locora.Identity.Application.Abstractions;
using Locora.Identity.Application.Features.Auth.Dtos;
using Locora.Identity.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;

namespace Locora.Identity.Application.Features.Auth.Commands.Login;

public sealed record LoginCommand(string Email, string Password) : ICommand<AuthResponseDto>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}

public sealed class LoginCommandHandler(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenService tokens,
    IValidator<LoginCommand> validator)
    : ICommandHandler<LoginCommand, AuthResponseDto>
{
    public async Task<Result<AuthResponseDto>> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        User? user = await users.GetByEmailAsync(User.NormalizeEmail(command.Email), cancellationToken);

        // The same error for unknown email and wrong password, so the endpoint cannot be
        // used to discover which addresses have accounts.
        if (user is null || !passwordHasher.Verify(command.Password, user.PasswordHash))
        {
            return Result.Failure<AuthResponseDto>(
                Error.Unauthorized("auth.invalid_credentials", "Email or password is incorrect."));
        }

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
