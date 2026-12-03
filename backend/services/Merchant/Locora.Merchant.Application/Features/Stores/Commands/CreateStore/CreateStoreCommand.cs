using FluentValidation;
using Locora.Merchant.Application.Abstractions;
using Locora.Merchant.Application.Features.Stores.Dtos;
using Locora.Merchant.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using MerchantEntity = Locora.Merchant.Domain.Entities.Merchant;

namespace Locora.Merchant.Application.Features.Stores.Commands.CreateStore;

public sealed record CreateStoreCommand(
    Guid MerchantId,
    string Name,
    string Address,
    double? Latitude,
    double? Longitude,
    TimeOnly? OpeningTime,
    TimeOnly? ClosingTime) : ICommand<StoreDto>;

public sealed class CreateStoreCommandValidator : AbstractValidator<CreateStoreCommand>
{
    public CreateStoreCommandValidator()
    {
        RuleFor(x => x.MerchantId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90).When(x => x.Latitude.HasValue);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180).When(x => x.Longitude.HasValue);
    }
}

public sealed class CreateStoreCommandHandler(
    IMerchantRepository merchants,
    IStoreRepository stores,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<CreateStoreCommand> validator) : ICommandHandler<CreateStoreCommand, StoreDto>
{
    public async Task<Result<StoreDto>> HandleAsync(
        CreateStoreCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        MerchantEntity merchant = await merchants.GetByIdAsync(command.MerchantId, cancellationToken)
            ?? throw new NotFoundException("merchant.not_found", "Merchant was not found.");

        // Admins manage every merchant; the owner check only binds actual merchants.
        if (!currentUser.IsInRole("admin"))
        {
            merchant.EnsureOwnedBy(currentUser.UserId);
        }

        var store = Store.Create(
            merchant,
            command.Name,
            command.Address,
            command.Latitude,
            command.Longitude,
            command.OpeningTime,
            command.ClosingTime,
            timeProvider);

        stores.Add(store);

        return StoreDto.FromDomain(store);
    }
}
