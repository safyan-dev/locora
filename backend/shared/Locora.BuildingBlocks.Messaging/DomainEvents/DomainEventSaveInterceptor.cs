using Locora.SharedKernel.Abstractions.DomainEvents;
using Locora.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Locora.BuildingBlocks.Messaging.DomainEvents;

/// <summary>
/// Drains domain events raised by tracked aggregates and lets their handlers write outbox
/// rows into the same transaction, immediately before the business change is saved.
/// </summary>
public sealed class DomainEventSaveInterceptor(
    IServiceProvider serviceProvider,
    ILogger<DomainEventSaveInterceptor> logger) : SaveChangesInterceptor
{
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);

        if (eventData.Context is { } context)
        {
            await DispatchAsync(context, cancellationToken).ConfigureAwait(false);
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken).ConfigureAwait(false);
    }

    private async Task DispatchAsync(DbContext context, CancellationToken cancellationToken)
    {
        var aggregates = context.ChangeTracker
            .Entries<AggregateRoot>()
            .Where(entry => entry.Entity.DomainEvents.Count > 0)
            .Select(entry => entry.Entity)
            .ToList();

        foreach (AggregateRoot aggregate in aggregates)
        {
            foreach (IDomainEvent domainEvent in aggregate.DomainEvents)
            {
                await InvokeHandlersAsync(domainEvent, cancellationToken).ConfigureAwait(false);
            }

            aggregate.ClearDomainEvents();
        }
    }

    private async Task InvokeHandlersAsync(IDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        Type handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());

        // The handler is registered as the concrete event type, so it cannot be cast to the
        // non-generic interface. Dispatch through a typed helper, as the CQRS dispatcher does.
        System.Reflection.MethodInfo invoker = typeof(DomainEventSaveInterceptor)
            .GetMethod(nameof(InvokeHandler), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .MakeGenericMethod(domainEvent.GetType());

        foreach (object? handler in serviceProvider.GetServices(handlerType))
        {
            if (handler is null)
            {
                continue;
            }

            logger.LogDebug("Dispatching domain event {EventType}", domainEvent.GetType().Name);

            await ((Task)invoker.Invoke(null, [handler, domainEvent, cancellationToken])!)
                .ConfigureAwait(false);
        }
    }

    private static Task InvokeHandler<TDomainEvent>(
        object handler,
        IDomainEvent domainEvent,
        CancellationToken cancellationToken)
        where TDomainEvent : IDomainEvent =>
        ((IDomainEventHandler<TDomainEvent>)handler).HandleAsync((TDomainEvent)domainEvent, cancellationToken);
}
