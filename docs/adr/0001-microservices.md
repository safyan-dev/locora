# ADR-0001: Microservices over a modular monolith

- **Status:** Accepted
- **Date:** 2026-12-01

## Context

Locora is a local commerce platform with five distinct business capabilities: identity,
merchants, catalog, orders and delivery. Each capability has its own data, its own rate of
change and its own operational needs, so each needs to be built and deployed on its own
schedule.

The capabilities differ in their pressure points. Catalog is read-heavy and benefits from
independent scaling and caching. Orders are write-heavy and demand transactional consistency
within their own boundary. Identity is security-sensitive and evolves on its own schedule.
Delivery integrates with external couriers and will change when those integrations do.

## Decision

Build five independently deployable services, each with its own API, Application, Domain and
Infrastructure projects, and its own database.

A modular monolith with clean internal boundaries was evaluated and set aside: it would keep
the deployment simple, but the product needs independent scaling for catalog, independent
release cadence for delivery integrations, and hard data isolation between identity and
commerce data. Those requirements are structural, not stylistic, so the boundaries are
enforced physically.

## Consequences

**Positive**
- Each service scales, deploys and fails independently.
- Database ownership is enforced by credentials, not convention.
- Technology choices can diverge per service.
- Boundaries are physical and therefore honest — a cross-service dependency fails to compile.

**Negative**
- Roughly 22 projects and considerable per-service wiring.
- Distributed debugging requires correlation IDs and tracing.
- No distributed transactions; consistency must be eventual across service boundaries.
- More infrastructure to run locally.

## Mitigations

- Identical project structure replicated per service, so the structure is predictable.
- Correlation IDs and structured logging wired from day one.
- Cross-cutting ASP.NET wiring duplicated per service rather than shared, keeping services
  deployable in isolation.
- Docker Compose makes the whole system one command locally.

## Alternatives considered

| Option | Why not |
|---|---|
| Modular monolith | Simpler to operate, but cannot meet the independent scaling, release cadence and data isolation requirements above |
| Two services (BFF + monolith) | Would not give catalog or delivery their own deployment and data boundary |
| Serverless functions per capability | Loses long-running process concerns, mismatched with EF Core + migrations |
