# ADR-0003: Database per service

- **Status:** Accepted
- **Date:** 2026-12-01

## Context

In a microservices system, sharing a database silently recouples services: a schema change in
one service breaks another, and transactions can span service boundaries in ways that cannot
be scaled or deployed independently. Locora explicitly requires that no service access another
service's data directly.

At the same time, running five PostgreSQL containers locally costs roughly five times the
memory for identical isolation guarantees at this stage.

## Decision

**One PostgreSQL instance hosting five separate databases**, each with a dedicated login role
that owns only its own database.

```
locora_identity  ← owned by locora_identity_svc
locora_merchant  ← owned by locora_merchant_svc
locora_catalog   ← owned by locora_catalog_svc
locora_order     ← owned by locora_order_svc
locora_delivery  ← owned by locora_delivery_svc
```

Isolation is enforced by **credentials and privileges**, not by convention:

- each role owns its database and the `public` schema within it
- `PUBLIC` is revoked from each database
- a role attempting `CONNECT` to another service's database is rejected by the server

Verified behaviour:

```
$ psql "postgres://locora_identity_svc:...@localhost:5434/locora_merchant"
FATAL: permission denied for database "locora_merchant"
DETAIL: User does not have CONNECT privilege.
```

## Consequences

**Positive**
- Cross-service queries are impossible at the database layer, not merely discouraged.
- One container to run locally, one volume to back up.
- Moving to instance-per-service later is a connection-string change; no schema or code
  changes are required.
- Backups and restores remain per-database.

**Negative**
- The instance is a single point of failure and a shared resource budget.
- A noisy service can affect others through shared memory and connection limits.
- Some teams will read "one server" as "one database" — the README and this ADR must be
  explicit.

## Rules this implies

1. No service reads or writes another service's tables. Ever.
2. Data another service needs is obtained through its API or an integration event.
3. No shared `DbContext`, no shared entity types, no cross-database views.
4. Reference data (a merchant id in an order) is stored as a copied identifier plus the fields
   needed at that moment — not as a foreign key across services.

## Alternatives considered

| Option | Why not |
|---|---|
| Single shared database and schema | Recouples services; violates the core requirement |
| Five containers from day one | 5× local memory for no additional isolation guarantee |
| Schema-per-service in one database | Weaker isolation; ownership is advisory rather than enforced |
