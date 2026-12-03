using Locora.SharedKernel.Abstractions.DomainEvents;

namespace Locora.SharedKernel.Domain;

/// <summary>
/// Base for roots that collect domain events. The persistence interceptor dispatches them
/// to registered handlers during save, so the events and any outbox rows they enqueue
/// commit in the same transaction as the business change.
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
