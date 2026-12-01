# ADR-0004: Custom lightweight CQRS abstractions

- **Status:** Accepted
- **Date:** 2026-12-01

## Context

Every service separates reads from writes: commands mutate state and usually return nothing,
queries return data and never mutate. Without an abstraction, controllers end up calling
services directly, and the pattern survives only as an unwritten convention that each
contributor has to be taught.

MediatR is the conventional answer. It is mature and well understood, but it is also a
third-party dependency that brings pipeline behaviours, notification semantics and its own
registration model — considerably more machinery than this codebase needs, and it would hide
the request-to-handler path behind framework internals.

## Decision

Implement a **minimal CQRS surface in `Locora.SharedKernel`**:

```csharp
ICommand                     IQuery<TResult>
ICommand<TResult>            IQueryHandler<in TQuery, TResult>
ICommandHandler<in TCommand>
ICommandHandler<in TCommand, TResult>
IDispatcher
```

`IDispatcher` resolves the handler for the request's runtime type and invokes it through
**declared contravariance** — no reflection `Invoke`, no `dynamic`:

```csharp
var handlerType = typeof(ICommandHandler<>).MakeGenericType(command.GetType());
var handler = (ICommandHandler<ICommand>)serviceProvider.GetRequiredService(handlerType);
return await handler.HandleAsync(command, cancellationToken);
```

Handlers return `Result` / `Result<T>` rather than throwing for expected failures.

## Consequences

**Positive**
- Zero third-party dependencies; the mechanism is inspectable in about 60 lines.
- No magic registration — a missing handler is a clear `GetRequiredService` failure.
- Handlers are ordinary DI-resolved classes, trivially unit-testable.
- `Result` makes expected failures explicit in a handler's signature.

**Negative**
- No pipeline behaviours out of the box; cross-cutting concerns are composed explicitly.
- No notifications/domain-event dispatch in-process (deliberately deferred).
- Slightly more ceremony per use case than a source-generated mediator.
- The convention has to be applied consistently by hand; no framework enforces it.

## Why not MediatR now

Adopting it later is mechanical: `ICommand` already matches its shape, so handlers gain an
attribute or a base type and the dispatcher is replaced in one place. Adding it before the
first command exists would mean carrying a dependency with nothing yet to justify it.

## Deliberately not built

- Pipeline behaviours (validation runs via the API exception handler over FluentValidation).
- In-process domain event dispatching.
- A generic repository. `DbContext` plus `IUnitOfWork` is sufficient; wrapping it adds
  indirection without removing a real dependency.
