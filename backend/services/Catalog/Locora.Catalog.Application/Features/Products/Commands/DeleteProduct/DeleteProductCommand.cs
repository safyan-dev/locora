using FluentValidation;
using Locora.Catalog.Application.Abstractions;
using Locora.Catalog.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;

namespace Locora.Catalog.Application.Features.Products.Commands.DeleteProduct;

public sealed record DeleteProductCommand(Guid Id) : ICommand;

public sealed class DeleteProductCommandValidator : AbstractValidator<DeleteProductCommand>
{
    public DeleteProductCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteProductCommandHandler(
    IProductRepository products,
    IStoreOwnershipValidator ownership,
    ICurrentUser currentUser,
    IValidator<DeleteProductCommand> validator) : ICommandHandler<DeleteProductCommand>
{
    public async Task<Result> HandleAsync(DeleteProductCommand command, CancellationToken cancellationToken = default)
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

        products.Remove(product);

        return Result.Success();
    }
}
