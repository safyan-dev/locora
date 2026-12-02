using Locora.SharedKernel.Abstractions.DomainEvents;

namespace Locora.SharedKernel.Domain;

/// <summary>
/// Base for roots that collect domain events. Events are drained by the persistence layer
/// after a successful save, so handlers always observe committed state.
/// </summary>
public abstract class AggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void Raise(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
