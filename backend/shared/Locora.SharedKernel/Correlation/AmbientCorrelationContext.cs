using Locora.SharedKernel.Abstractions.Correlation;

namespace Locora.SharedKernel.Correlation;

/// <summary>
/// Ambient correlation store backed by <see cref="AsyncLocal{T}"/>, so it flows into
/// background continuations without being passed through every signature.
/// </summary>
public sealed class AmbientCorrelationContext : ICorrelationContext
{
    private static readonly AsyncLocal<CorrelationState> _state = new();

    public string CorrelationId => _state.Value?.CorrelationId ?? string.Empty;

    public string? CausationId => _state.Value?.CausationId;

    public void Set(string correlationId, string? causationId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);

        _state.Value = new CorrelationState(correlationId, causationId);
    }

    private sealed record CorrelationState(string CorrelationId, string? CausationId);
}
