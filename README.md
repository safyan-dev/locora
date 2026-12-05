# Locora

A local commerce platform: merchants publish a catalogue, customers order from them, couriers
deliver.

The backend is five independently deployable services behind an API gateway, each owning its own
PostgreSQL database. Two React applications sit on top, one for customers and one for merchants
and couriers.

Business features, inter-service messaging and credential sign-in (register/login with password
hashing and JWT issuance) are implemented in the Identity service. There is no external identity
provider; Locora issues its own tokens.

---

## Features

**Customers** — browse merchants and stores, browse products by category, cart, checkout, track a
delivery, cancel an order.

**Merchants and couriers** — manage a merchant and its stores, manage categories and products,
accept, reject and advance orders, register as a courier and update delivery status.

---

## Architecture

### High-level design

Clients talk only to the gateway. Services own their data and communicate asynchronously.

```mermaid
flowchart LR
    subgraph clients[Clients]
        customer["Customer app :5173"]
        admin["Admin app :5174"]
    end

    gateway["API Gateway (YARP) :5020<br/>routing · CORS · rate limiting"]

    subgraph services[Services]
        identity["Identity :5001"]
        merchant["Merchant :5002"]
        catalog["Catalog :5003"]
        order["Order :5004"]
        delivery["Delivery :5005"]
    end

    subgraph data[Data]
        db1[("locora_identity")]
        db2[("locora_merchant")]
        db3[("locora_catalog")]
        db4[("locora_order")]
        db5[("locora_delivery")]
        broker[("RabbitMQ")]
    end

    customer --> gateway
    admin --> gateway
    gateway --> identity
    gateway --> merchant
    gateway --> catalog
    gateway --> order
    gateway --> delivery

    identity --> db1
    merchant --> db2
    catalog --> db3
    order --> db4
    delivery --> db5

    order -.->|"order.placed, order.ready"| broker
    broker -.-> delivery
    catalog -.->|"availability changed"| broker
    broker -.-> order
```

Two rules hold this together:

- A service never reads another service's database. Isolation is enforced by database roles, not
  convention.
- A service does not call another service to change state. It publishes an event.

### Low-level design

Each service is four projects. Dependencies point inward, so the domain has no knowledge of
persistence, HTTP, or other services.

```mermaid
flowchart TD
    api["API<br/>controllers · middleware · DI"]
    infra["Infrastructure<br/>DbContext · repositories · migrations · consumers"]
    app["Application<br/>commands · queries · validators · event handlers"]
    domain["Domain<br/>entities · enums · business rules"]

    api --> app
    api --> infra
    infra --> app
    app --> domain
```

A request is handled in one direction only:

```
gateway → controller → command/query handler → aggregate method → EF Core → own database
```

The handler is responsible for validation and authorization; the aggregate is responsible for the
rule. Neither knows about the other service.

---

## Services

| Service | Responsibility | Port |
|---|---|---|
| Identity | Authentication and roles | 5001 |
| Merchant | Merchants and their stores | 5002 |
| Catalog | Categories and products | 5003 |
| Order | Cart, checkout and order lifecycle | 5004 |
| Delivery | Couriers, deliveries and tracking | 5005 |
| Gateway | Routing, CORS and rate limiting | 5020 |

---

## Service architecture

Every service is built the same way and shares the same libraries.

| | Library | Responsibility |
|---|---|---|
| custom | `Locora.SharedKernel` | `Result`/`Error`, CQRS contracts, dispatcher, `AggregateRoot` |
| custom | `Locora.BuildingBlocks.Contracts` | integration event contracts and routing keys |
| custom | `Locora.BuildingBlocks.Messaging` | outbox, inbox, RabbitMQ transport, background workers |
| builtin | ASP.NET Core, EF Core 10, Npgsql | host and persistence |
| builtin | YARP, Serilog, FluentValidation, Swashbuckle | gateway, logging, validation, API documentation |
| builtin | RabbitMQ.Client, OpenTelemetry, HealthChecks | messaging, tracing, health probes |

The frontend is a pnpm workspace. `customer-app` and `admin-app` share `packages/ui`,
`api-client`, `auth`, `types`, `utils` and `config`, so a component or a config is written once.

---

## Domain-Driven Design

These are the DDD practices actually in the code, not an aspiration.

**Aggregates enforce their own rules.** State changes go through methods — `Order.Place`,
`Order.Confirm`, `Product.ChangeAvailability`. Setters are private, so an invalid state cannot be
reached from outside the aggregate.

**Domain events.** Aggregates raise them; a handler inside the same service converts them into
integration events. A domain event never leaves its service.

**Explicit state machines.** Order and delivery status are enums with a transition table. Any
transition outside it throws `DomainException` and becomes a `409`/`400` with a stable code.

**Explicit failure.** Expected failures return `Result` with an `Error`, not an exception.
Exceptions are for the unexpected. Both are mapped to ProblemDetails at the API boundary.

**One unit of work.** The dispatcher commits once per command, which makes a checkout that
touches several aggregates atomic without a transaction abstraction.

**Bounded contexts.** One model and one database per service. Where a service needs another's data
(store ownership, product price) it depends on an interface, and the implementation is
replaceable.

---

## Tech stack

| Area | Choice |
|---|---|
| Runtime | .NET 10 (SDK 10.0.302), C# latest |
| Persistence | EF Core 10.0.15, Npgsql 10.0.4, one migration set per service |
| Database | PostgreSQL 17 |
| Gateway | YARP 2.3.0 |
| Messaging | RabbitMQ 4, RabbitMQ.Client 7.3.0 |
| Validation · logging · docs | FluentValidation 12.2, Serilog 11.0, Swashbuckle 11.0 |
| Observability | OpenTelemetry 1.21 |
| Frontend | React 19, TypeScript 5.9, Vite 8, Tailwind CSS 4, shadcn/ui, TanStack Query 5 |
| Tooling | pnpm 12 workspaces, Docker Compose |

---

## Conventional commits

Commits follow [Conventional Commits](https://www.conventionalcommits.org):

```
<type>(<scope>): <description>

feat(catalog): add product availability endpoint
fix(orders): reject cancel once an order is ready
```

Allowed types: `build`, `chore`, `ci`, `docs`, `feat`, `fix`, `perf`, `refactor`, `revert`,
`style`, `test`.

A `commit-msg` hook enforces the format. Enable it once per clone:

```bash
git config core.hooksPath scripts/hooks
```

---

## Code quality

Quality is enforced by the build, so it is not a review concern.

- **C# analyzers** run at `latest-recommended`, covering usage, reliability and style rules.
  `.editorconfig` is the contract — file-scoped namespaces, naming rules, `var` policy. Every
  suppressed rule carries a comment explaining why.
- **Warnings are errors.** `TreatWarningsAsErrors`, so nothing accumulates silently.
- **Central package management.** Versions are declared only in `Directory.Packages.props`.
- **Formatting** is checked with `dotnet format --verify-no-changes`.
- **Frontend** uses TypeScript `strict` with `noUncheckedIndexedAccess`; ESLint fails on any
  warning.

```bash
cd backend && dotnet build Locora.sln -c Release && dotnet format Locora.sln --verify-no-changes
cd ../frontend && pnpm -r lint && pnpm -r typecheck
```

---

## How to run

Requires .NET SDK 10.0.302, Node 22+ and Docker.

Start the backend:

```bash
cp .env.example .env
docker compose up -d --build
```

Apply migrations once against the fresh databases:

```bash
cd backend
dotnet tool restore

for s in Identity Merchant Catalog Order Delivery; do
  dotnet dotnet-ef database update \
    -p services/$s/Locora.$s.Infrastructure \
    -s services/$s/Locora.$s.Infrastructure
done
```

Start the frontend:

```bash
cd frontend
pnpm install
pnpm dev:customer     # http://localhost:5173
pnpm dev:admin        # http://localhost:5174
```

Sign in with email and password through the Identity service (register is
`POST /api/identity/auth/register`, login is `POST /api/identity/auth/login`); both apps have
sign-in forms wired to these endpoints. A development-only token minter is still available in
Development for exercising APIs directly:

```bash
curl -X POST http://localhost:5020/api/identity/dev/token \
  -H 'Content-Type: application/json' \
  -d '{"subject":"11111111-1111-1111-1111-111111111111","roles":["merchant"]}'
```

OpenAPI documents are at `/swagger` on each service port. The RabbitMQ management UI is at
http://localhost:15672. PostgreSQL is published on 5434 to avoid a local instance on 5432.

## Development data

The seed tool fills the databases with a realistic development dataset using
[Bogus](https://github.com/bchavez/Bogus) — merchants across all three types, stores, categories,
catalogue products and a week of orders in every state, plus couriers and deliveries.
Customer-visible copy (merchant names, descriptions, addresses, product blurbs) is curated in
`tools/Locora.Seed/Content.cs`, the randomizer seed is pinned, and product photography is
self-hosted: `scripts/vendor-seed-images.sh` downloads the curated set into both apps'
`public/img/seed/`, and the seed references those local paths. `--reset` is the reset for any

```bash
cd backend
dotnet run --project tools/Locora.Seed -c Release -- --reset
```

`--reset` truncates the seeded tables first, so the command is repeatable. Records are created
through the domain factories, so the data obeys the same rules as data created through the API.

The seed also creates four identity accounts (skipped when they already exist), all with the
password `Locora123!`:

| Account | Role | Notes |
|---|---|---|
| `admin@locora.dev` | admin | Platform administration |
| `merchant@locora.dev` | merchant | Owns the first seeded merchant, so the dashboard is populated |
| `courier@locora.dev` | courier | Has the first seeded courier profile |
| `customer@locora.dev` | customer | Sign in to place and track orders |

The dataset is deliberate rather than random: 10 merchants per category (restaurant, grocery,
pharmacy), one store each, exactly 10 products per store drawn from a category-appropriate
catalogue, and 240 orders spread across the last week in every lifecycle state. Products and
merchants carry a cover image URL suitable for the storefront cards.
