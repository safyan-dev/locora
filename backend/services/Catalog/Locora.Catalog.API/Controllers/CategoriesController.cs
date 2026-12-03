using Locora.Catalog.API.Extensions;
using Locora.Catalog.Application.Features.Categories.Commands.CreateCategory;
using Locora.Catalog.Application.Features.Categories.Commands.DeleteCategory;
using Locora.Catalog.Application.Features.Categories.Commands.UpdateCategory;
using Locora.Catalog.Application.Features.Categories.Dtos;
using Locora.Catalog.Application.Features.Categories.Queries.GetCategoriesByStore;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Locora.Catalog.API.Controllers;

[ApiController]
[Route("api")]
public sealed class CategoriesController(IDispatcher dispatcher) : ControllerBase
{
    public sealed record CreateCategoryRequest(string Name, string? Description);

    public sealed record UpdateCategoryRequest(string Name, string? Description);

    [HttpPost("stores/{storeId:guid}/categories")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        Guid storeId,
        [FromBody] CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<CategoryDto> result = await dispatcher.SendAsync(
            new CreateCategoryCommand(storeId, request.Name, request.Description),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("stores/{storeId:guid}/categories")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListByStore(Guid storeId, CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<CategoryDto>> result = await dispatcher.QueryAsync(new GetCategoriesByStoreQuery(storeId), cancellationToken);
        return result.ToActionResult();
    }

    [HttpPut("categories/{id:guid}")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Result<CategoryDto> result = await dispatcher.SendAsync(
            new UpdateCategoryCommand(id, request.Name, request.Description),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete("categories/{id:guid}")]
    [Authorize(Policy = AuthenticationExtensions.MerchantOrAdminPolicy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        Result result = await dispatcher.SendAsync(new DeleteCategoryCommand(id), cancellationToken);
        return result.ToActionResult();
    }
}
