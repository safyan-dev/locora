using FluentValidation;
using Locora.Catalog.Application.Abstractions;
using Locora.Catalog.Application.Features.Categories.Dtos;
using Locora.Catalog.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;

namespace Locora.Catalog.Application.Features.Categories.Commands.CreateCategory;

public sealed record CreateCategoryCommand(Guid StoreId, string Name, string? Description)
    : ICommand<CategoryDto>;

public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(x => x.StoreId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class CreateCategoryCommandHandler(
    ICategoryRepository categories,
    IStoreOwnershipValidator ownership,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<CreateCategoryCommand> validator) : ICommandHandler<CreateCategoryCommand, CategoryDto>
{
    public async Task<Result<CategoryDto>> HandleAsync(
        CreateCategoryCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        string userId = currentUser.UserId
            ?? throw new ForbiddenException("An authenticated merchant is required.");

        if (!await ownership.IsOwnedByAsync(command.StoreId, userId, cancellationToken))
        {
            throw new ForbiddenException("You do not manage this store.");
        }

        if (await ownership.IsSuspendedAsync(command.StoreId, cancellationToken))
        {
            throw new DomainException(
                "merchant.suspended",
                "A suspended merchant cannot manage this store's catalog.");
        }

        var category = Category.Create(command.StoreId, command.Name, command.Description, timeProvider);
        categories.Add(category);

        return CategoryDto.FromDomain(category);
    }
}
