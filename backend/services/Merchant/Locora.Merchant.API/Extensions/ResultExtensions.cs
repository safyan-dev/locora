using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Mvc;

namespace Locora.Merchant.API.Extensions;

internal static class ResultExtensions
{
    internal static IActionResult ToActionResult(this Result result) =>
        result.IsSuccess ? new NoContentResult() : Problem(result.Error);

    internal static IActionResult ToActionResult<T>(this Result<T> result) =>
        result.IsSuccess ? new OkObjectResult(result.Value) : Problem(result.Error);

    internal static IActionResult ToCreatedResult<T>(this Result<T> result, string routeName, object routeValues) => result.IsFailure ? Problem(result.Error) : (IActionResult)new CreatedAtRouteResult(routeName, routeValues, result.Value);

    internal static ObjectResult Problem(Error error)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodeFor(error.Type),
            Title = error.Code,
            Detail = error.Message,
            Extensions = { ["code"] = error.Code },
        };

        return new ObjectResult(problem) { StatusCode = problem.Status };
    }

    private static int StatusCodeFor(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.Failure => throw new NotImplementedException(),
        _ => StatusCodes.Status400BadRequest,
    };
}
