# Locora

Locora is a local commerce platform — the software behind ordering from neighbourhood shops,
restaurants and stores. It is built as a set of microservices: five independently deployable
services behind a YARP API gateway, each owning its own PostgreSQL database, with clean
architecture layering and a React customer app.

**This repository contains the service foundation.** Projects, wiring, infrastructure, health
checks, observability and routing are in place and running. Business features come next — no
endpoints or domain logic are implemented yet.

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
     └──────────┴───────────┴───────────┴──────────┘
                            │
                            ▼
                    RabbitMQ :5672 / :15672
```

See `docs/architecture/` for the detailed diagrams.

---

## Technology stack

| Area | Choice |
|---|---|
| Runtime | .NET 10 / ASP.NET Core |
| Language | C# (nullable, file-scoped namespaces, analyzers, warnings-as-errors) |
| Persistence | Entity Framework Core 10 + Npgsql |
| Database | PostgreSQL 17 |
| Gateway | YARP 2.3 |
| Messaging | RabbitMQ 4 (broker provisioned; bus implementation deferred) |
| Validation | FluentValidation |
| Logging | Serilog (structured, console) |
| Observability | OpenTelemetry (OTLP, opt-in endpoint) |
| API docs | Swashbuckle / OpenAPI (per service) |
| Frontend | React 19 · TypeScript · Vite · React Router · Axios |
| Infrastructure | Docker · Docker Compose |

---

## Service responsibilities

| Service | Owns | Port |
|---|---|---|
| **Identity** | Authentication, users, roles. JWT bearer validation is wired. | 5001 |
| **Merchant** | Merchant profiles, stores, locations, opening hours | 5002 |
| **Catalog** | Product catalogs, categories, menus, pricing, availability | 5003 |
| **Order** | Shopping cart, checkout, order lifecycle | 5004 |
| **Delivery** | Delivery assignment and delivery status | 5005 |
| **Gateway** | Routing, CORS, rate limiting — no business logic | 5020 |

Each service owns its database. **No service may read another service's database** — enforced
by separate roles with `CONNECT` denied across databases.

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
│   ├── Locora.<Service>.Domain/          # entities, value objects, events — zero dependencies
│   ├── Locora.<Service>.Application/     # use cases, validators — depends on Domain + SharedKernel
│   ├── Locora.<Service>.Infrastructure/  # DbContext, EF configs — depends on Application
│   └── Locora.<Service>.API/             # host, composition root — depends on Application + Infrastructure
└── shared/Locora.SharedKernel/    # contracts + primitives; no ASP.NET, no EF Core

frontend/customer-app/             # React + TypeScript + Vite
infrastructure/                    # postgres init scripts, rabbitmq, monitoring
docs/                              # architecture diagrams, ADRs
docker-compose.yml
```

Dependency direction — **Domain knows nothing**, and dependencies point inward:

```
Domain  ◄──  Application  ◄──  Infrastructure
                  ▲                  ▲
                  └────── API ───────┘
```

`SharedKernel` is referenced by Application and never by Domain.

---

## Prerequisites

- .NET SDK **10.0.302** (`dotnet --version`)
- Node.js **22+** and npm
- Docker Desktop

---

## Run everything with Docker Compose

```bash
cp .env.example .env
docker compose up -d --build
docker compose ps            # all services should report (healthy)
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
| Routed health | http://localhost:5020/api/identity/health/ready |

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

## API Gateway routing

| Route | Cluster | Service |
|---|---|---|
| `/api/identity/{**catch-all}` | identity | Identity :5001 |
| `/api/merchants/{**catch-all}` | merchant | Merchant :5002 |
| `/api/catalog/{**catch-all}` | catalog | Catalog :5003 |
| `/api/orders/{**catch-all}` | order | Order :5004 |
| `/api/delivery/{**catch-all}` | delivery | Delivery :5005 |

Routes are **configuration-based** (`appsettings.json`) with **no path transforms**: the
gateway and service see identical paths, so Swagger, route matching and logs never diverge.
Environment overrides use `ReverseProxy__Clusters__<name>__Destinations__primary__Address`.

---

## Database ownership

| Service | Database | Role |
|---|---|---|
| Identity | `locora_identity` | `locora_identity_svc` |
| Merchant | `locora_merchant` | `locora_merchant_svc` |
| Catalog | `locora_catalog` | `locora_catalog_svc` |
| Order | `locora_order` | `locora_order_svc` |
| Delivery | `locora_delivery` | `locora_delivery_svc` |

One PostgreSQL instance hosts five physically separate databases. Isolation is enforced by
credentials: each role owns only its own database and is denied `CONNECT` on the others.
See `docs/adr/0003-database-per-service.md`.

---

## Code quality

Quality is enforced by the build, not by review:

- **Central package management** — versions live only in `Directory.Packages.props`.
- **`TreatWarningsAsErrors`** — any warning fails the build.
- **Roslyn analyzers** — `AnalysisLevel=latest-recommended`, style rules on, `.editorconfig` as the contract.
- **Nullable reference types** enabled everywhere.
- **`dotnet format --verify-no-changes`** as the formatting gate.
- **Frontend** — TypeScript `strict` plus `noUncheckedIndexedAccess` and `exactOptionalPropertyTypes`; ESLint with `--max-warnings 0`.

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
| Global exceptions | `IExceptionHandler` → RFC 9457 ProblemDetails (`code`, `errors`) |
| Validation | FluentValidation registered per service; failures surface as 400 |
| Health checks | `/health` (liveness) and `/health/ready` (Postgres + RabbitMQ) |
| Observability | OpenTelemetry tracing; OTLP export only when an endpoint is configured |
| API docs | Swagger per service, JWT bearer scheme on Identity |
| Config | `appsettings.{Environment}.json` + environment variables |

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
docker compose ps                                               # 8 containers healthy
```
