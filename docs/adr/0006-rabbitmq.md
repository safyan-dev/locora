# ADR-0006: RabbitMQ for asynchronous messaging

- **Status:** Accepted
- **Date:** 2026-12-01

## Context

Services must eventually react to each other's state changes — an order placed should inform
delivery, a merchant closed should affect catalog visibility. Calling another service
synchronously for this creates temporal coupling: if the callee is down, the caller fails,
and a checkout becomes a chain of blocking HTTP calls.

## Decision

Use **RabbitMQ** as the message broker, with a **contract-first** approach: `IEventBus` and
`IIntegrationEvent` live in `Locora.SharedKernel` today, the broker runs in Docker Compose
today, but the transport implementation is deliberately deferred.

### What exists now

- `IEventBus.PublishAsync<TEvent>` and `IIntegrationEvent` (`EventId`, `OccurredOn`, `EventName`)
- `IIntegrationEventHandler<in TEvent>`
- `rabbitmq:4-management-alpine` in Compose, with a management UI and a ping health check
- a `rabbitmq` readiness check registered in every service

### What is deferred, and why

`RabbitMqEventBus` belongs in a future `backend/shared/Locora.BuildingBlocks.Messaging`
project — **not** in `Locora.SharedKernel`. Putting a RabbitMQ client in the shared kernel
would force every consumer of the kernel to depend on a transport, which violates the rule
that the kernel stays free of infrastructure concerns.

Writing the transport now would mean designing exchanges, queues, routing keys and retry
semantics with no real event to validate them against. The contract ships first; the
implementation follows the first integration event.

## Why RabbitMQ

- Mature, well-understood AMQP semantics with predictable routing (direct, topic, fanout).
- The management UI makes message flow visible when diagnosing delivery and retry behaviour.
- First-class Docker support; a single container suffices locally.
- Dead-letter queues and per-queue TTLs cover the retry and poison-message cases this system
  will need.
- .NET 7.x client is async-native with a clean channel abstraction.

## Consequences

**Positive**
- Callers do not block on callees; a consumer outage delays work rather than failing it.
- Services remain independently deployable — a new consumer requires no producer change.
- The broker can be observed directly, making eventual consistency tractable.

**Negative**
- Eventual consistency becomes a first-class concern in the UI and in domain rules.
- Message duplication is unavoidable; **consumers must be idempotent**, keyed on `EventId`.
- Ordering is per-queue only, not global.
- Another piece of infrastructure to run, monitor and secure.

## Rules this implies

1. Persistent, durable queues for business events; no auto-delete for anything that matters.
2. Consumers are idempotent — `EventId` is the deduplication key.
3. Failures go to a dead-letter queue, never silently dropped.
4. Messages are versioned; a published contract is a public API.
5. Events describe facts that already happened (`OrderPlaced`), never commands
   (`PlaceOrder`) — commands would recouple the publisher to the consumer's behaviour.

## Alternatives considered

| Option | Why not |
|---|---|
| Synchronous HTTP between services | Temporal coupling; a checkout chain fails whenever one link is down |
| Kafka | Excellent for high-throughput event streaming and log replay; operationally heavier and unnecessary at this scale |
| Azure Service Bus / SQS | Cloud-specific, conflicting with a locally runnable Docker stack |
| Outbox-only, no broker | Delivers nothing to consumers without a broker to deliver through |

## Note on the transactional outbox

Once events matter, publishing from inside a database transaction is unsafe — the message can
be lost if the transaction rolls back after publishing, or duplicated if publishing is retried.
The outbox pattern (write the event to the service's own database in the same transaction, then
relay it) is the intended approach when the transport lands. It requires a table in each
service's database, which is why it is not part of the current foundation.
