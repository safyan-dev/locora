namespace Locora.SharedKernel.Abstractions.DomainEvents;

/// <summary>
/// Something important that happened inside this service's own domain.
/// Domain events never cross a service boundary; integration events are derived from them.
/// </summary>
public interface IDomainEvent
{
    Guid EventId { get; }

    DateTimeOffset OccurredAt { get; }
}
