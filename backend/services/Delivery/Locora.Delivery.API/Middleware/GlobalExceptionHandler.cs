using FluentValidation;
using Locora.SharedKernel.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Locora.Delivery.API.Middleware;

internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService = problemDetailsService;
    private readonly ILogger<GlobalExceptionHandler> _logger = logger;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        ProblemDetails problemDetails = exception switch
        {
            ApplicationExceptionBase applicationException => BuildProblemDetails(
                httpContext,
                StatusCodeFor(applicationException.Error.Type),
                applicationException.Error.Code,
                applicationException.Message),
            ValidationException validationException => BuildValidationProblemDetails(httpContext, validationException),

            // Lost a concurrency race (e.g. two dispatchers assigning one courier): the state
            // the caller based its decision on is stale, so retry with fresh data.
            DbUpdateConcurrencyException => BuildProblemDetails(
                httpContext,
                StatusCodes.Status409Conflict,
                "concurrency_conflict",
                "The resource was modified concurrently. Retry with fresh data."),
            _ => BuildProblemDetails(
                httpContext,
                StatusCodes.Status500InternalServerError,
                "server_error",
                "An unexpected error occurred."),
        };

        if (exception is not ApplicationExceptionBase and not ValidationException)
        {
            _logger.LogError(exception, "Unhandled exception for {Path}", httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails,
        });
    }

    private static ProblemDetails BuildProblemDetails(
        HttpContext httpContext,
        int statusCode,
        string code,
        string detail) => new()
        {
            Status = statusCode,
            Title = code,
            Detail = detail,
            Instance = httpContext.Request.Path,
            Extensions = { ["code"] = code },
        };

    private static HttpValidationProblemDetails BuildValidationProblemDetails(
        HttpContext httpContext,
        ValidationException validationException)
    {
        var errors = validationException.Errors
            .GroupBy(failure => failure.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).ToArray());

        return new HttpValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "validation_failed",
            Instance = httpContext.Request.Path,
        };
    }

    private static int StatusCodeFor(SharedKernel.Results.ErrorType type) => type switch
    {
        SharedKernel.Results.ErrorType.Validation => StatusCodes.Status400BadRequest,
        SharedKernel.Results.ErrorType.NotFound => StatusCodes.Status404NotFound,
        SharedKernel.Results.ErrorType.Conflict => StatusCodes.Status409Conflict,
        SharedKernel.Results.ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        SharedKernel.Results.ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        SharedKernel.Results.ErrorType.Failure => StatusCodes.Status400BadRequest,
        _ => StatusCodes.Status400BadRequest,
    };
}
