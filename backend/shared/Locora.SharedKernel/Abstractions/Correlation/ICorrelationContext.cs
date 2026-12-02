namespace Locora.SharedKernel.Abstractions.Correlation;

/// <summary>
/// Ambient correlation identifier. Set once per request or per consumed message so that
/// logs, outbox rows and downstream messages share one trace.
/// </summary>
public interface ICorrelationContext
{
    string CorrelationId { get; }

    string? CausationId { get; }

    void Set(string correlationId, string? causationId = null);
}
