# Clean Architecture layers

Every Locora service is split into four projects. Dependencies point inward: the domain is
the centre and knows nothing about the world around it.

```mermaid
graph TD
    subgraph "Outer ring — delivery"
        API["API<br/>Controllers, middleware, DI composition,<br/>Serilog, Swagger, health checks"]
    end

    subgraph "Infrastructure — implementation detail"
        INF["Infrastructure<br/>DbContext, EF configurations,<br/>UnitOfWork, external adapters"]
    end

    subgraph "Application — use cases"
        APP["Application<br/>Commands, queries, handlers,<br/>validators, DTOs"]
    end

    subgraph "Domain — the core"
        DOM["Domain<br/>Entities, value objects,<br/>domain events, repository contracts"]
    end

    API --> APP
    API --> INF
    INF --> APP
    APP --> DOM
```

## What belongs where

### Domain
Entities, aggregate roots, value objects, domain events and repository *contracts*. No EF
Core attributes, no ASP.NET Core types, no DTOs, no framework packages at all. If a rule can
be violated by a future entity, it belongs here.

### Application
One class per use case, orchestrated through the CQRS abstractions in `Locora.SharedKernel`:
`ICommand` / `IQuery` with matching handlers, all returning `Result` / `Result<T>`. Validators
live here. The layer knows the domain model; it does not know whether persistence is
PostgreSQL or anything else.

### Infrastructure
`<Service>DbContext`, `IEntityTypeConfiguration<T>` implementations, the `IUnitOfWork` adapter
and anything that talks to the outside world. This is the only layer that references EF Core.

### API
The composition root. `Program.cs` wires Application and Infrastructure, adds middleware
(correlation IDs, exception handling), Serilog, Swagger, health checks and OpenTelemetry. It
is the only layer that references ASP.NET Core.

## Cross-cutting concerns without breaking the rules

`Locora.SharedKernel` holds the abstractions the inner layers need — `Result`, `Error`,
`ICommand`, `IQuery`, `IDispatcher`, `IUnitOfWork`, `IEventBus`, `IDateTimeProvider` — and
references nothing but DI abstractions. ASP.NET-specific wiring (exception handler, Serilog,
health checks) stays in each API project, so the shared kernel never acquires a web
framework dependency.

## The trade-off

The duplicated per-service wiring (Serilog setup, exception handler, correlation middleware)
is deliberate. Sharing it would require a shared ASP.NET package, which would couple the
deployment of five independent services. Roughly two files per API is a cheaper price than
that coupling. See `docs/adr/0001-microservices.md`.
