using FluentValidation;
using Locora.Merchant.Application.Abstractions;
using Locora.Merchant.Application.Features.Merchants.Dtos;
using Locora.Merchant.Domain.Enums;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using MerchantEntity = Locora.Merchant.Domain.Entities.Merchant;

namespace Locora.Merchant.Application.Features.Merchants.Commands.CreateMerchant;

public sealed record CreateMerchantCommand(
    string Name,
    string Description,
    MerchantType MerchantType,
    string Email,
    string PhoneNumber,
    string? ImageUrl) : ICommand<MerchantDto>;

public sealed class CreateMerchantCommandValidator : AbstractValidator<CreateMerchantCommand>
{
    public CreateMerchantCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.MerchantType).IsInEnum();
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.ImageUrl).MaximumLength(500);
    }
}

public sealed class CreateMerchantCommandHandler(
    IMerchantRepository merchants,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<CreateMerchantCommand> validator) : ICommandHandler<CreateMerchantCommand, MerchantDto>
{
    public async Task<Result<MerchantDto>> HandleAsync(
        CreateMerchantCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        string ownerId = currentUser.UserId
            ?? throw new ForbiddenException("An authenticated user is required.");

        if (await merchants.ExistsForOwnerAsync(ownerId, cancellationToken))
        {
            throw new DomainException(
                "merchant.already_exists",
                "This account already has a merchant profile.");
        }

        var merchant = MerchantEntity.Create(
            ownerId,
            command.Name,
            command.Description,
            command.MerchantType,
            command.Email,
            command.PhoneNumber,
            timeProvider);

        merchant.SetImageUrl(command.ImageUrl);

        merchants.Add(merchant);

        return MerchantDto.FromDomain(merchant);
    }
}
