using Locora.Catalog.API.Extensions;
using Locora.Catalog.Application.Features.Products.Commands.ChangeProductAvailability;
using Locora.Catalog.Application.Features.Products.Commands.CreateProduct;
using Locora.Catalog.Application.Features.Products.Commands.DeleteProduct;
using Locora.Catalog.Application.Features.Products.Commands.UpdateProduct;
using Locora.Catalog.Application.Features.Products.Dtos;
using Locora.Catalog.Application.Features.Products.Queries.GetProductById;
using Locora.Catalog.Application.Features.Products.Queries.GetProductsByStore;
using Locora.Catalog.Application.Features.Products.Queries.SearchProducts;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Locora.Catalog.API.Controllers;

[ApiController]
[Route("api")]
public sealed class ProductsController(IDispatcher dispatcher) : ControllerBase
{
    public sealed record CreateProductRequest(
        Guid CategoryId,
        string Name,
        string Description,
        decimal Price,
        string? ImageUrl);

    public sealed record UpdateProductRequest(
        string Name,
        string Description,
        decimal Price,
        string? ImageUrl);

    public sealed record ChangeAvailabilityRequest(bool IsAvailable);

    [HttpPost("stores/{storeId:guid}/products")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        Guid storeId,
        [FromBody] CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<ProductDto> result = await dispatcher.SendAsync(
            new CreateProductCommand(
                storeId,
                request.CategoryId,
                request.Name,
                request.Description,
                request.Price,
                request.ImageUrl),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("stores/{storeId:guid}/products")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<ProductDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListByStore(
        Guid storeId,
        [FromQuery] Guid? categoryId,
        [FromQuery] bool? isAvailable,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        Result<PagedResult<ProductDto>> result = await dispatcher.QueryAsync(
            new GetProductsByStoreQuery(storeId, categoryId, isAvailable, minPrice, maxPrice, sort, page, pageSize),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("products/{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        Result<ProductDto> result = await dispatcher.QueryAsync(new GetProductByIdQuery(id), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("products/search")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<ProductDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] Guid? storeId,
        [FromQuery] Guid? categoryId,
        [FromQuery] bool? isAvailable,
        [FromQuery] string? search,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        Result<PagedResult<ProductDto>> result = await dispatcher.QueryAsync(
            new SearchProductsQuery(storeId, categoryId, isAvailable, search, minPrice, maxPrice, sort, page, pageSize),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPut("products/{id:guid}")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateProductRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<ProductDto> result = await dispatcher.SendAsync(
            new UpdateProductCommand(id, request.Name, request.Description, request.Price, request.ImageUrl),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPatch("products/{id:guid}/availability")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangeAvailability(
        Guid id,
        [FromBody] ChangeAvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<ProductDto> result = await dispatcher.SendAsync(
            new ChangeProductAvailabilityCommand(id, request.IsAvailable),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete("products/{id:guid}")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        Result result = await dispatcher.SendAsync(new DeleteProductCommand(id), cancellationToken);
        return result.ToActionResult();
    }
}
