using FluentValidation;
using Locora.Catalog.Application.Abstractions;
using Locora.Catalog.Application.Features.Products.Dtos;
using Locora.Catalog.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;

namespace Locora.Catalog.Application.Features.Products.Commands.CreateProduct;

public sealed record CreateProductCommand(
    Guid StoreId,
    Guid CategoryId,
    string Name,
    string Description,
    decimal Price,
    string? ImageUrl) : ICommand<ProductDto>;

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.StoreId).NotEmpty();
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Price).GreaterThan(0).WithMessage("Product price must be greater than zero.");
        RuleFor(x => x.ImageUrl).MaximumLength(500);
    }
}

public sealed class CreateProductCommandHandler(
    IProductRepository products,
    ICategoryRepository categories,
    IStoreOwnershipValidator ownership,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<CreateProductCommand> validator) : ICommandHandler<CreateProductCommand, ProductDto>
{
    public async Task<Result<ProductDto>> HandleAsync(
        CreateProductCommand command,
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

        if (!await categories.ExistsInStoreAsync(command.CategoryId, command.StoreId, cancellationToken))
        {
            throw new DomainException(
                "product.category_mismatch",
                "The category does not belong to the specified store.");
        }

        var product = Product.Create(
            command.StoreId,
            command.CategoryId,
            command.Name,
            command.Description,
            command.Price,
            command.ImageUrl,
            timeProvider);

        products.Add(product);

        return ProductDto.FromDomain(product);
    }
}
