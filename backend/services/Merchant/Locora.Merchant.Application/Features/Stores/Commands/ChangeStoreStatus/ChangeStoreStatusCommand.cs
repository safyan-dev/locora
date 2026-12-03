using FluentValidation;
using Locora.Merchant.Application.Abstractions;
using Locora.Merchant.Application.Features.Stores.Dtos;
using Locora.Merchant.Domain.Entities;
using Locora.Merchant.Domain.Enums;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using MerchantEntity = Locora.Merchant.Domain.Entities.Merchant;

namespace Locora.Merchant.Application.Features.Stores.Commands.ChangeStoreStatus;

public sealed record ChangeStoreStatusCommand(Guid Id, bool IsOpen) : ICommand<StoreDto>;

public sealed class ChangeStoreStatusCommandValidator : AbstractValidator<ChangeStoreStatusCommand>
{
    public ChangeStoreStatusCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ChangeStoreStatusCommandHandler(
    IMerchantRepository merchants,
    IStoreRepository stores,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<ChangeStoreStatusCommand> validator) : ICommandHandler<ChangeStoreStatusCommand, StoreDto>
{
    public async Task<Result<StoreDto>> HandleAsync(
        ChangeStoreStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        Store store = await stores.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException("store.not_found", "Store was not found.");

        MerchantEntity merchant = await merchants.GetByIdAsync(store.MerchantId, cancellationToken)
            ?? throw new NotFoundException("merchant.not_found", "Merchant was not found.");

        // Admins manage every store; the owner check only binds actual merchants.
        bool isAdmin = currentUser.IsInRole("admin");
        if (!isAdmin)
        {
            merchant.EnsureOwnedBy(currentUser.UserId);
        }

        // A suspended merchant must not operate as an active merchant, including flipping
        // its storefront open/closed. Admins keep platform override.
        if (!isAdmin && merchant.Status == MerchantStatus.Suspended)
        {
            throw new DomainException(
                "merchant.suspended",
                "A suspended merchant cannot change its store status.");
        }

        store.ChangeStatus(command.IsOpen, timeProvider);

        return StoreDto.FromDomain(store);
    }
}
