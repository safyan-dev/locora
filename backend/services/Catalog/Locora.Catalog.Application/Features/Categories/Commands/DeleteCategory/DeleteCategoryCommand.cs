using FluentValidation;
using Locora.Catalog.Application.Abstractions;
using Locora.Catalog.Application.Features.Products.Dtos;
using Locora.Catalog.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;

namespace Locora.Catalog.Application.Features.Categories.Commands.DeleteCategory;

public sealed record DeleteCategoryCommand(Guid Id) : ICommand;

public sealed class DeleteCategoryCommandValidator : AbstractValidator<DeleteCategoryCommand>
{
    public DeleteCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteCategoryCommandHandler(
    ICategoryRepository categories,
    IProductRepository products,
    IStoreOwnershipValidator ownership,
    ICurrentUser currentUser,
    IValidator<DeleteCategoryCommand> validator) : ICommandHandler<DeleteCategoryCommand>
{
    public async Task<Result> HandleAsync(DeleteCategoryCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        Category category = await categories.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException("category.not_found", "Category was not found.");

        string userId = currentUser.UserId
            ?? throw new ForbiddenException("An authenticated merchant is required.");

        if (!await ownership.IsOwnedByAsync(category.StoreId, userId, cancellationToken))
        {
            throw new ForbiddenException("You do not manage this store.");
        }

        if (await ownership.IsSuspendedAsync(category.StoreId, cancellationToken))
        {
            throw new DomainException(
                "merchant.suspended",
                "A suspended merchant cannot manage this store's catalog.");
        }

        (IReadOnlyList<ProductDto> items, _) = await products.SearchAsync(
            new ProductFilter(category.StoreId, category.Id, null, null, null, null, null),
            1,
            1,
            cancellationToken);

        if (items.Count > 0)
        {
            throw new DomainException(
                "category.not_empty",
                "A category that still contains products cannot be deleted.");
        }

        categories.Remove(category);

        return Result.Success();
    }
}
