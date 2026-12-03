using FluentValidation;
using Locora.Catalog.Application.Abstractions;
using Locora.Catalog.Application.Features.Products.Dtos;
using Locora.Catalog.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;

namespace Locora.Catalog.Application.Features.Products.Commands.UpdateProduct;

public sealed record UpdateProductCommand(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    string? ImageUrl) : ICommand<ProductDto>;

public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Price).GreaterThan(0).WithMessage("Product price must be greater than zero.");
        RuleFor(x => x.ImageUrl).MaximumLength(500);
    }
}

public sealed class UpdateProductCommandHandler(
    IProductRepository products,
    IStoreOwnershipValidator ownership,
    ICurrentUser currentUser,
    IDateTimeProvider timeProvider,
    IValidator<UpdateProductCommand> validator) : ICommandHandler<UpdateProductCommand, ProductDto>
{
    public async Task<Result<ProductDto>> HandleAsync(
        UpdateProductCommand command,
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

        product.Update(command.Name, command.Description, command.Price, command.ImageUrl, timeProvider);

        return ProductDto.FromDomain(product);
    }
}
