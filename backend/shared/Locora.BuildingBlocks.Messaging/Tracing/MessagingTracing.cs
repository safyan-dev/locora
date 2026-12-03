using System.Diagnostics;
using System.Text;

namespace Locora.BuildingBlocks.Messaging.Tracing;

/// <summary>
/// Distributed tracing for integration events. The publisher emits a span and propagates the
/// W3C trace context in the AMQP headers, so the consumer's span joins the same trace even
/// though the two activities happen seconds (or services) apart.
/// </summary>
public static class MessagingTracing
{
    public const string SourceName = "Locora.BuildingBlocks.Messaging";

    public const string TraceParentHeader = "traceparent";

    internal static readonly ActivitySource Source = new(SourceName);

    internal static void PropagateTraceContext(IDictionary<string, object?> headers, Activity activity) => headers[TraceParentHeader] = Encoding.UTF8.GetBytes($"00-{activity.TraceId}-{activity.SpanId}-01");

    internal static ActivityContext? TryParseTraceContext(IDictionary<string, object?>? headers)
    {
        if (headers is null || !headers.TryGetValue(TraceParentHeader, out object? value))
        {
            return null;
        }

        string? traceParent = value switch
        {
            byte[] bytes => Encoding.UTF8.GetString(bytes),
            string text => text,
            _ => null,
        };

        if (string.IsNullOrWhiteSpace(traceParent))
        {
            return null;
        }

        try
        {
            return ActivityContext.Parse(traceParent, traceState: null);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
