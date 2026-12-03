using FluentValidation;
using Locora.Catalog.Application.Abstractions;
using Locora.Catalog.Application.Features.Categories.Dtos;
using Locora.Catalog.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;

namespace Locora.Catalog.Application.Features.Categories.Commands.UpdateCategory;

public sealed record UpdateCategoryCommand(Guid Id, string Name, string? Description) : ICommand<CategoryDto>;

public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class UpdateCategoryCommandHandler(
    ICategoryRepository categories,
    IStoreOwnershipValidator ownership,
    ICurrentUser currentUser,
    IValidator<UpdateCategoryCommand> validator) : ICommandHandler<UpdateCategoryCommand, CategoryDto>
{
    public async Task<Result<CategoryDto>> HandleAsync(
        UpdateCategoryCommand command,
        CancellationToken cancellationToken = default)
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

        category.Update(command.Name, command.Description);

        return CategoryDto.FromDomain(category);
    }
}
