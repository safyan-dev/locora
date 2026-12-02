# Locora

Locora is a local commerce platform — the software behind ordering from neighbourhood shops,
restaurants and stores. It is built as a set of microservices: five independently deployable
services behind a YARP API gateway, each owning its own PostgreSQL database, with clean
architecture layering and a React customer app.

Merchants create stores, publish catalogs and manage orders. Customers browse merchants and
products, build a cart, place an order and follow its progress. Couriers pick up and deliver
those orders.

---

## Architecture at a glance

```
                    React (Vite) :5173
                            │
                            ▼
                YARP API Gateway :5020
        routing · CORS · rate limiting · correlation
                            │
     ┌──────────┬───────────┼───────────┬──────────┐
     ▼          ▼           ▼           ▼          ▼
 Identity   Merchant     Catalog      Order    Delivery
   :5001      :5002       :5003       :5004     :5005
     │          │           │           │          │
     ▼          ▼           ▼           ▼          ▼
 locora_    locora_     locora_     locora_    locora_
 identity   merchant    catalog     order      delivery
```

See `docs/architecture/` for the detailed diagrams.

---

## Technology stack

| Area | Choice |
|---|---|
| Runtime | .NET 10 / ASP.NET Core |
| Language | C# (nullable, file-scoped namespaces, analyzers, warnings-as-errors) |
| Persistence | Entity Framework Core 10 + Npgsql, migrations per service |
| Database | PostgreSQL 17 |
| Gateway | YARP 2.3 |
| Messaging | RabbitMQ 4 · transactional outbox · idempotent inbox · 12 integration events |
| Validation | FluentValidation |
| Logging | Serilog (structured, console) |
| Observability | OpenTelemetry (OTLP, opt-in endpoint) |
| API docs | Swashbuckle / OpenAPI (per service) |
| Frontend | React 19 · TypeScript · Vite · React Router · Axios |
| Testing | xUnit + `WebApplicationFactory` integration tests |
| Infrastructure | Docker · Docker Compose |

---

## Service responsibilities

| Service | Owns | Port |
|---|---|---|
| **Identity** | Authentication, users, roles (`sub` claim + role policies) | 5001 |
| **Merchant** | Merchants and their stores | 5002 |
| **Catalog** | Categories and products per store | 5003 |
| **Order** | Cart, checkout, order lifecycle | 5004 |
| **Delivery** | Couriers, delivery assignment, tracking history | 5005 |
| **Gateway** | Routing, CORS, rate limiting — no business logic | 5020 |

Each service owns its database. **No service may read another service's database** — enforced
by separate roles with `CONNECT` denied across databases.

---

## Domain model

### Merchant

`Merchant` — owner (`sub` of an identity user), name, description, type
(`Restaurant | Grocery | Pharmacy`), email, phone, status (`Pending | Active | Suspended`).
`Store` — belongs to a merchant; name, address, optional coordinates and opening hours,
open/closed flag.

A merchant starts `Pending`, and only `Active` merchants appear in public listings. A suspended
merchant cannot create stores. Only the owner may modify a merchant or its stores.

### Catalog

`Category` — belongs to a store.
`Product` — belongs to a store **and** a category; name, description, price, image, availability.

Price must be greater than zero. A category that still contains products cannot be deleted.
Only the store's owner may manage its catalog.

### Order

`Order` — customer, store, generated order number, status, subtotal, delivery fee, total,
delivery address, notes, and its line items.
`OrderItem` — product id plus **name and price captured at checkout**, so the order stays an
accurate record after the catalog changes.
`Cart` / `CartItem` — one active cart per customer, restricted to products from a single store.

### Delivery

`Courier` — identity user, name, phone, availability.
`Delivery` — one per order, assigned courier, status, pickup and delivery addresses, delivered
timestamp.
`DeliveryStatusHistory` — append-only record of every status change.

---

## Business workflows

**Merchant setup**

1. The merchant account is created (`POST /api/merchants`) and starts `Pending`.
2. A store is added (`POST /api/merchants/{id}/stores`).
3. Categories and products are published for that store.

**Order lifecycle**

```
Pending ──► Confirmed ──► Preparing ──► Ready
   │            │
   ├─► Rejected │
   └─► Cancelled└─► Cancelled
```

Any other transition is rejected with `400` and `order.invalid_transition`. Merchants confirm,
reject and advance preparation. Customers cancel their own orders while `Pending` or `Confirmed`.

**Checkout** resolves product names and prices server-side, computes the subtotal, adds the
delivery fee, generates the order number, and saves the order together with the cart removal in
a single transaction.

**Delivery lifecycle**

```
Pending ──► Assigned ──► PickedUp ──► InTransit ──► Delivered
                 │            │            │
                 └────────────┴────────────┴──► Failed
```

Assignment requires an available courier, and completing or failing a delivery frees the courier
again. Every transition appends an entry to the delivery history.

---

## API endpoints

All routes are reachable through the gateway on `:5020`.

### Merchant

| Method | Endpoint |
|---|---|
| POST | `/api/merchants` |
| GET | `/api/merchants` |
| GET | `/api/merchants/{id}` |
| GET | `/api/merchants/me` |
| PUT | `/api/merchants/{id}` |
| POST | `/api/merchants/{id}/stores` |
| GET | `/api/merchants/{id}/stores` |
| GET | `/api/stores/{id}` |
| PUT | `/api/stores/{id}` |
| PATCH | `/api/stores/{id}/status` |

### Catalog

| Method | Endpoint |
|---|---|
| POST | `/api/stores/{storeId}/categories` |
| GET | `/api/stores/{storeId}/categories` |
| PUT | `/api/categories/{id}` |
| DELETE | `/api/categories/{id}` |
| POST | `/api/stores/{storeId}/products` |
| GET | `/api/stores/{storeId}/products` |
| GET | `/api/products/{id}` |
| GET | `/api/products/search` |
| PUT | `/api/products/{id}` |
| PATCH | `/api/products/{id}/availability` |
| DELETE | `/api/products/{id}` |

### Order

| Method | Endpoint |
|---|---|
| POST | `/api/cart/items` |
| GET | `/api/cart` |
| PATCH | `/api/cart/items/{id}` |
| DELETE | `/api/cart/items/{id}` |
| DELETE | `/api/cart` |
| POST | `/api/orders` |
| GET | `/api/orders/{id}` |
| GET | `/api/orders/my` |
| GET | `/api/stores/{storeId}/orders` |
| PATCH | `/api/orders/{id}/confirm` |
| PATCH | `/api/orders/{id}/reject` |
| PATCH | `/api/orders/{id}/preparing` |
| PATCH | `/api/orders/{id}/ready` |
| PATCH | `/api/orders/{id}/cancel` |

### Delivery

| Method | Endpoint |
|---|---|
| POST | `/api/couriers` |
| PATCH | `/api/couriers/me/availability` |
| GET | `/api/couriers/me/deliveries` |
| POST | `/api/deliveries` |
| GET | `/api/deliveries/{id}` |
| GET | `/api/orders/{orderId}/delivery` |
| POST | `/api/deliveries/{id}/assign` |
| PATCH | `/api/deliveries/{id}/pickup` |
| PATCH | `/api/deliveries/{id}/in-transit` |
| PATCH | `/api/deliveries/{id}/delivered` |
| PATCH | `/api/deliveries/{id}/failed` |
| GET | `/api/deliveries/{id}/history` |

### Authorization

| Policy | Role claim |
|---|---|
| `Customer` | `customer` |
| `Merchant` | `merchant` |
| `Courier` | `courier` |
| `Admin` | `admin` |

Public reads — merchant and product browsing — are anonymous. Ownership is checked in the
application layer, so an id supplied by a client is never treated as proof of ownership.

---

## Solution structure

```
backend/
├── Locora.sln
├── Directory.Build.props          # TFM, nullable, warnings-as-errors, analyzers
├── Directory.Packages.props       # central package versions — no versions in csproj
├── global.json                    # pinned SDK
├── gateway/Locora.ApiGateway/     # YARP
├── services/<Service>/
│   ├── Locora.<Service>.Domain/          # entities, enums, business rules
│   ├── Locora.<Service>.Application/     # commands, queries, DTOs, validators
│   ├── Locora.<Service>.Infrastructure/  # DbContext, EF configs, repositories, migrations
│   └── Locora.<Service>.API/             # host, controllers, middleware, composition root
├── shared/Locora.SharedKernel/    # Result, CQRS contracts, dispatcher, primitives
├── shared/Locora.BuildingBlocks.Contracts/  # integration event contracts
├── shared/Locora.BuildingBlocks.Messaging/  # outbox, inbox, RabbitMQ transport
├── infrastructure/                 # postgres init scripts, rabbitmq, monitoring
└── tests/Locora.Api.Tests/

frontend/                          # pnpm workspace
├── apps/customer-app/             # customer experience      (:5173)
├── apps/admin-app/                # operations console       (:5174)
└── packages/{ui,api-client,auth,types,utils,config}

docs/                              # architecture diagrams, ADRs
docker-compose.yml
```

Dependencies point inward:

```
Domain  ◄──  Application  ◄──  Infrastructure
                  ▲                  ▲
                  └────── API ───────┘
```

`SharedKernel` is referenced by Application; Domain references only `SharedKernel` primitives.

---

## Prerequisites

- .NET SDK **10.0.302** (`dotnet --version`)
- Node.js **22+** and npm
- Docker Desktop

---

## Running the platform

### Everything in Docker

```bash
cp .env.example .env
docker compose up -d --build
docker compose ps            # all services should report (healthy)
```

Then apply migrations once against the fresh databases:

```bash
cd backend
dotnet tool restore

for service in Merchant Catalog Order Delivery; do
  dotnet dotnet-ef database update \
    -p services/$service/Locora.$service.Infrastructure \
    -s services/$service/Locora.$service.Infrastructure
done
```

| Endpoint | URL |
|---|---|
| Gateway | http://localhost:5020 |
| Identity Swagger | http://localhost:5001/swagger |
| Merchant Swagger | http://localhost:5002/swagger |
| Catalog Swagger | http://localhost:5003/swagger |
| Order Swagger | http://localhost:5004/swagger |
| Delivery Swagger | http://localhost:5005/swagger |
| RabbitMQ management | http://localhost:15672 |
| Gateway health | http://localhost:5020/health |

Stop: `docker compose down`. Reset volumes and databases: `docker compose down -v`.

### Port note

PostgreSQL is published on **5434**, not 5432, to avoid colliding with other local Postgres
instances. Override with `POSTGRES_PORT` in `.env`.

---

## Run services locally (without Docker)

Start the infrastructure first:

```bash
docker compose up -d postgres rabbitmq
```

Then run services individually:

```bash
cd backend
dotnet run --project services/Identity/Locora.Identity.API        # :5001
dotnet run --project services/Merchant/Locora.Merchant.API        # :5002
dotnet run --project services/Catalog/Locora.Catalog.API          # :5003
dotnet run --project services/Order/Locora.Order.API              # :5004
dotnet run --project services/Delivery/Locora.Delivery.API        # :5005
dotnet run --project gateway/Locora.ApiGateway                    # :5020
```

Or start them all at once:

```bash
./scripts/start-all.sh
```

### Frontend

```bash
cd frontend/customer-app
npm install
npm run dev          # http://localhost:5173
npm run lint         # eslint, zero warnings allowed
npm run build        # tsc -b && vite build
```

`VITE_API_BASE_URL` points at the gateway (`http://localhost:5020`). No Vite proxy is used —
**all** backend traffic goes through the gateway.

---

## Tests

Endpoint tests run in-process against an in-memory database, so no containers are required:

```bash
cd backend
dotnet test tests/Locora.Api.Tests
```

There is one integration test per endpoint — 48 in total — covering the success path,
authorization policy and ownership rejection for each route. Every test host gets an isolated
database, so tests do not interfere with each other.

---

## Getting a token locally

The Identity service ships a **Development-only** endpoint so the platform can be exercised
without an external provider:

```bash
curl -X POST http://localhost:5020/api/identity/dev/token \
  -H 'Content-Type: application/json' \
  -d '{"subject":"11111111-1111-1111-1111-111111111111","roles":["merchant"]}'
```

It returns `404` outside the Development environment.

---

## API Gateway routing

| Route | Cluster | Service |
|---|---|---|
| `/api/identity/{**catch-all}` | identity | Identity :5001 |
| `/api/stores/{storeId}/categories/{**catch-all}` | catalog | Catalog :5003 |
| `/api/stores/{storeId}/products/{**catch-all}` | catalog | Catalog :5003 |
| `/api/stores/{storeId}/orders` | order | Order :5004 |
| `/api/stores/{**catch-all}` | merchant | Merchant :5002 |
| `/api/merchants/{**catch-all}` | merchant | Merchant :5002 |
| `/api/products/{**catch-all}` | catalog | Catalog :5003 |
| `/api/categories/{**catch-all}` | catalog | Catalog :5003 |
| `/api/cart/{**catch-all}` | order | Order :5004 |
| `/api/orders/{orderId}/delivery/{**catch-all}` | delivery | Delivery :5005 |
| `/api/orders/{**catch-all}` | order | Order :5004 |
| `/api/couriers/{**catch-all}` | delivery | Delivery :5005 |
| `/api/deliveries/{**catch-all}` | delivery | Delivery :5005 |

Several routes share the `/api/stores` and `/api/orders` prefixes, so each carries an explicit
`Order` value and the gateway resolves most-specific-first. Paths are forwarded **unchanged** —
no transforms — so the gateway and service always see the same path.

---

## Database ownership

| Service | Database | Role |
|---|---|---|
| Identity | `locora_identity` | `locora_identity_svc` |
| Merchant | `locora_merchant` | `locora_merchant_svc` |
| Catalog | `locora_catalog` | `locora_catalog_svc` |
| Order | `locora_order` | `locora_order_svc` |
| Delivery | `locora_delivery` | `locora_delivery_svc` |

One PostgreSQL instance hosts five physically separate databases. Each service has its own
`DbContext` and its own migration set. Isolation is enforced by credentials: each role owns only
its own database and is denied `CONNECT` on the others.
See `docs/adr/0003-database-per-service.md`.

---

## Code quality

Quality is enforced by the build, not by review:

- **Central package management** — versions live only in `Directory.Packages.props`.
- **`TreatWarningsAsErrors`** — any warning fails the build.
- **Roslyn analyzers** — `AnalysisLevel=latest-recommended`, style rules on, `.editorconfig` as the contract.
- **Nullable reference types** enabled everywhere.
- **`dotnet format --verify-no-changes`** as the formatting gate.
- **Frontend** — TypeScript `strict` plus `noUncheckedIndexedAccess`; ESLint with `--max-warnings 0`.

```bash
cd backend && dotnet build Locora.sln -c Release
dotnet format Locora.sln --verify-no-changes
cd ../frontend/customer-app && npm run lint && npm run build
```

---

## Cross-cutting concerns

| Concern | Implementation |
|---|---|
| Structured logging | Serilog, console sink, `Service`/`Application`/`CorrelationId` properties |
| Correlation IDs | `X-Correlation-Id` accepted or generated, echoed, pushed into log context |
| Global exceptions | `IExceptionHandler` → RFC 9457 ProblemDetails (`code`), mapped by error type |
| Validation | FluentValidation per command; failures surface as 400 with field errors |
| Health checks | `/health` (liveness) and `/health/ready` (Postgres + RabbitMQ) |
| Observability | OpenTelemetry tracing; OTLP export only when an endpoint is configured |
| API docs | Swagger per service, JWT bearer scheme on Identity |
| Config | `appsettings.{Environment}.json` + environment variables |

Commands are committed once by the dispatcher after a successful handler, so a command touching
several aggregates — such as checkout — saves atomically.

---

## Event-driven communication

Services publish business facts as **integration events** and never call each other
synchronously for state changes. Delivery is **at-least-once**, made safe by an outbox on the
producer and an inbox on the consumer.

### Two kinds of event

| | Domain event | Integration event |
|---|---|---|
| Lives in | the owning service's Domain layer | `Locora.BuildingBlocks.Contracts` |
| Meaning | something happened inside this service | a fact other services may act on |
| Crosses services | never | always |
| Example | `OrderPlacedDomainEvent` | `OrderPlacedIntegrationEvent` |

An aggregate raises a domain event (`Order.Place`, `Product.ChangeAvailability`,
`Delivery.MarkDelivered`, …). A **handler inside the same service** turns it into an integration
event and writes it to the outbox — inside the same transaction as the business change.

### Reliability

```
command ──► aggregate raises domain event
         ──► SaveChangesAsync
               ├─ interceptor dispatches the domain event
               ├─ handler writes an outbox row        ← same transaction
               └─ business rows commit together
         ──► OutboxPublisherWorker polls, publishes to RabbitMQ
         ──► consumer: InboxGuard inserts the event id, runs the handler, commits once
```

- **Outbox** — `outbox_messages` per service. A failed publish increments `RetryCount`;
  after 5 attempts the row is kept with `Status = Failed` for investigation.
- **Inbox** — `inbox_messages` per service. A duplicate `EventId` is skipped without effect;
  a failing handler does not mark the event processed, so the broker can redeliver.
- **Failure routing** — a consumer that throws `Nack`s without requeue, so RabbitMQ moves the
  message to `local-commerce.events.dlx` instead of hot-looping.

### Topology

| Item | Value |
|---|---|
| Exchange | `local-commerce.events` (topic, durable) |
| Dead-letter exchange | `local-commerce.events.dlx` |
| `delivery.order-placed` | `order.placed` |
| `delivery.order-ready` | `order.ready` |
| `order.catalog-availability` | `catalog.product-availability-changed` |
| `external.integrations` | `order.confirmed`, `delivery.completed` |

All queues are durable and declare `x-dead-letter-exchange`, so topology is provisioned by the
consumers themselves on startup — nothing to create by hand.

### Event flows

| Flow | Producer | Effect |
|---|---|---|
| Order placed | Order | Delivery creates the delivery record |
| Order confirmed | Order | External adapter (notification/analytics seam) |
| Order ready | Order | Delivery flags `IsReadyForPickup` |
| Delivery completed | Delivery | External adapter |
| Availability changed | Catalog | Order updates its `product_availability` projection |

### Correlation and tracing

`X-Correlation-Id` is captured per request into an ambient `ICorrelationContext` and written to
the outbox row. The consumer restores it before handling, so one id spans the HTTP request, the
outbox row, the broker message and the downstream write.

### External integrations

`IExternalIntegrationHandler<TEvent>` is the seam for third-party adapters. Adapters subscribe to
**integration** events only — never domain events — and keep provider SDKs and credentials out of
the business services. A logging adapter is wired to `order.confirmed` and `delivery.completed` to
prove it; no real provider is integrated.

---

## Known limitations

These are deliberate for this phase and are the natural next steps:

- **Store ownership and product prices are still configuration-backed**
  (`Catalog:StoreOwners`, `Order:StoreOwners`, `Order:Products`). Ownership is a candidate for
  a lookup; prices could move to an event-fed projection.
- **Delivery pickup address is a store reference** (`store:{StoreId}`) because the order event
  carries no street address; a Merchant lookup would resolve it.
- **The availability projection is availability only** — no pricing, stock or reservation.
- **Delivery creation no longer needs an explicit call** — it is event-driven from `order.placed`.
- **No payments, refunds, inventory reservation or promotions.**
- **Order numbers are random** rather than sequential; uniqueness comes from a unique index.
- **Free-text product search** uses PostgreSQL `ILIKE`, so it is exercised against the running
  stack rather than the in-memory test provider.

---

## Documentation

- `docs/architecture/high-level.md` — system context
- `docs/architecture/service-dependencies.md` — project and runtime dependencies
- `docs/architecture/clean-architecture-layers.md` — layer rules
- `docs/architecture/request-flow.md` — request lifecycle with correlation ID
- `docs/adr/` — 7 Architecture Decision Records

---

## Verification checklist

```bash
curl -s localhost:5020/health                                   # Healthy
curl -s localhost:5020/api/identity/health/ready                # Healthy
curl -s localhost:5001/swagger/v1/swagger.json | head -c 120    # OpenAPI document
cd backend && dotnet build Locora.sln -c Release                # 0 warnings, 0 errors
dotnet test tests/Locora.Api.Tests                              # 48 passing
docker compose ps                                               # containers healthy
```
