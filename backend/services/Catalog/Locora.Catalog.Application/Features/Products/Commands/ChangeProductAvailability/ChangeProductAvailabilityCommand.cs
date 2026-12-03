using FluentValidation;
using Locora.Catalog.Application.Abstractions;
using Locora.Catalog.Application.Features.Products.Dtos;
using Locora.Catalog.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;

namespace Locora.Catalog.Application.Features.Products.Commands.ChangeProductAvailability;

public sealed record ChangeProductAvailabilityCommand(Guid Id, bool IsAvailable) : ICommand<ProductDto>;

public sealed class ChangeProductAvailabilityCommandValidator : AbstractValidator<ChangeProductAvailabilityCommand>
{
    public ChangeProductAvailabilityCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ChangeProductAvailabilityCommandHandler(
    IProductRepository products,
    IStoreOwnershipValidator ownership,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<ChangeProductAvailabilityCommand> validator) : ICommandHandler<ChangeProductAvailabilityCommand, ProductDto>
{
    public async Task<Result<ProductDto>> HandleAsync(
        ChangeProductAvailabilityCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        Product product = await products.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException("product.not_found", "Product was not found.");

        string userId = currentUser.UserId
            ?? throw new ForbiddenException("An authenticated merchant is required.");

        if (!await ownership.IsOwnedByAsync(product.StoreId, userId, cancellationToken))
        {
            throw new ForbiddenException("You do not manage this store.");
        }

        if (await ownership.IsSuspendedAsync(product.StoreId, cancellationToken))
        {
            throw new DomainException(
                "merchant.suspended",
                "A suspended merchant cannot manage this store's catalog.");
        }

        product.ChangeAvailability(command.IsAvailable, timeProvider);

        return ProductDto.FromDomain(product);
    }
}
