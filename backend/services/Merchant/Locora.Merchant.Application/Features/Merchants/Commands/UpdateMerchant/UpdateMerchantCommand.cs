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

namespace Locora.Merchant.Application.Features.Merchants.Commands.UpdateMerchant;

public sealed record UpdateMerchantCommand(
    Guid Id,
    string Name,
    string Description,
    MerchantType MerchantType,
    string Email,
    string PhoneNumber,
    string? ImageUrl) : ICommand<MerchantDto>;

public sealed class UpdateMerchantCommandValidator : AbstractValidator<UpdateMerchantCommand>
{
    public UpdateMerchantCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.MerchantType).IsInEnum();
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.ImageUrl).MaximumLength(500);
    }
}

public sealed class UpdateMerchantCommandHandler(
    IMerchantRepository merchants,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<UpdateMerchantCommand> validator) : ICommandHandler<UpdateMerchantCommand, MerchantDto>
{
    public async Task<Result<MerchantDto>> HandleAsync(
        UpdateMerchantCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        MerchantEntity merchant = await merchants.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException("merchant.not_found", "Merchant was not found.");

        // Admins manage every merchant; the owner check only binds actual merchants.
        if (!currentUser.IsInRole("admin"))
        {
            merchant.EnsureOwnedBy(currentUser.UserId);
        }

        merchant.Update(
            command.Name,
            command.Description,
            command.MerchantType,
            command.Email,
            command.PhoneNumber,
            timeProvider);

        merchant.SetImageUrl(command.ImageUrl);

        return MerchantDto.FromDomain(merchant);
    }
}
