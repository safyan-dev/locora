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

namespace Locora.Merchant.Application.Features.Merchants.Commands.ChangeMerchantStatus;

public sealed record ChangeMerchantStatusCommand(Guid Id, MerchantStatus Status) : ICommand<MerchantDto>;

public sealed class ChangeMerchantStatusCommandValidator : AbstractValidator<ChangeMerchantStatusCommand>
{
    public ChangeMerchantStatusCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Status)
            .IsInEnum()
            .Must(status => status is MerchantStatus.Active or MerchantStatus.Suspended)
            .WithMessage("A merchant can only be activated or suspended, never set back to pending.");
    }
}

/// <summary>
/// Platform review of a merchant: activation moves a Pending merchant onto the storefront,
/// suspension pulls it off. A platform decision, so only admins may call it.
/// </summary>
public sealed class ChangeMerchantStatusCommandHandler(
    IMerchantRepository merchants,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<ChangeMerchantStatusCommand> validator) : ICommandHandler<ChangeMerchantStatusCommand, MerchantDto>
{
    public async Task<Result<MerchantDto>> HandleAsync(
        ChangeMerchantStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        if (!currentUser.IsInRole("admin"))
        {
            throw new ForbiddenException("Only admins can change a merchant's status.");
        }

        MerchantEntity merchant = await merchants.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException("merchant.not_found", "Merchant was not found.");

        if (command.Status == MerchantStatus.Active)
        {
            merchant.Activate(timeProvider);
        }
        else
        {
            merchant.Suspend(timeProvider);
        }

        return MerchantDto.FromDomain(merchant);
    }
}
