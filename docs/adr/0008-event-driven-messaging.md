# ADR-0008: Transactional outbox, idempotent inbox and RabbitMQ

- **Status:** Accepted
- **Date:** 2026-12-02

## Context

Services must react to each other's business facts without synchronous coupling. Delivery must
learn that an order was placed; the order side must learn that a product became unavailable.
Calling across services directly makes every checkout depend on every other service being up.

Publishing directly from a handler is also unsafe: if the database commit fails after the
message is sent, the rest of the platform acts on an order that does not exist. If the process
crashes between commit and publish, the message is lost.

## Decision

**Publish via a transactional outbox, consume via an idempotent inbox, transport over RabbitMQ.**

1. Aggregates raise **domain events**; `AggregateRoot` collects them.
2. An EF `SaveChangesInterceptor` dispatches those events **during** `SaveChangesAsync`.
3. Handlers translate domain events into **integration events** and write them to
   `outbox_messages` through the same `DbContext`.
4. Business rows and the outbox row commit in **one transaction**.
5. `OutboxPublisherWorker` polls pending rows and publishes them to RabbitMQ.
6. Consumers wrap every handler in `InboxGuard`, which records the event id and commits it with
   the handler's own changes.

Messaging code lives outside `SharedKernel`: `Locora.BuildingBlocks.Contracts` holds the event
contracts (no dependencies) and `Locora.BuildingBlocks.Messaging` holds RabbitMQ, outbox and
inbox. The kernel keeps only CQRS, `Result` and primitives.

## Why RabbitMQ

- Mature topic exchanges with predictable routing keys.
- Durable queues and persistent messages out of the box.
- Dead-letter exchanges solve poison messages without custom retry infrastructure.
- The management UI makes topology and backlog visible while debugging.
- The v7 .NET client is async-native with automatic recovery.

## Why the interceptor rather than the dispatcher

The CQRS dispatcher already commits once per command. Draining domain events inside
`SavingChangesAsync` means handlers run while the `DbContext` is open, so their outbox writes
join the same transaction. Handlers, dispatcher and existing business code needed no changes.

## Consequences

**Positive**
- No lost events: a message exists only if its business change committed.
- No phantom events: a rollback removes the outbox row too.
- Consumers are idempotent, so at-least-once delivery is safe.
- Adding a consumer requires no producer change.
- One correlation id spans request → outbox → broker → consumer.

**Negative**
- Publishing is asynchronous, so consumers observe the event **after** the fact.
- Outbox and inbox rows accumulate; they need periodic pruning in production.
- The polling worker adds latency (up to one interval) and a small amount of DB load.
- At-least-once means handlers must stay idempotent by design, not by accident.

## Rules this implies

1. Handlers never publish directly; they enqueue.
2. Integration events carry identifiers and the fields a consumer needs — never entities.
3. A consumer's business write and its inbox row share one transaction.
4. Failures go to the dead-letter exchange; a message is never silently dropped.
5. Domain events never leave their owning service.

## Deliberately not built

Saga orchestration, event sourcing, a schema registry, and a CQRS read model are out of scope.
Consumers are plain handlers, not state machines.
