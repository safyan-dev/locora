using Microsoft.Extensions.Primitives;
using Serilog.Context;

namespace Locora.Order.API.Middleware;

internal sealed class CorrelationIdMiddleware(RequestDelegate next, Locora.SharedKernel.Abstractions.Correlation.ICorrelationContext correlationContext)
{
    private const string HeaderName = "X-Correlation-Id";

    private readonly RequestDelegate _next = next;
    private readonly Locora.SharedKernel.Abstractions.Correlation.ICorrelationContext _correlationContext = correlationContext;

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        string correlationId = context.Request.Headers.TryGetValue(HeaderName, out StringValues provided)
            && !string.IsNullOrWhiteSpace(provided)
                ? provided.ToString()
                : Guid.NewGuid().ToString();

        context.TraceIdentifier = correlationId;
        context.Response.Headers[HeaderName] = correlationId;

        // Make the correlation id ambient so outbox rows and published events inherit it.
        _correlationContext.Set(correlationId);

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await _next(context);
        }
    }
}
