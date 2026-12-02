# Locora Frontend

A pnpm monorepo containing two independently deployable applications that talk to the five
backend services through the API Gateway.

| App | Dev URL | Deployment | Audience |
|---|---|---|---|
| `@locora/customer-app` | http://localhost:5173 | `app.example.com` | Customers — browse, cart, checkout, track orders |
| `@locora/admin-app` | http://localhost:5174 | `admin.example.com` | Merchants and couriers — manage stores, catalog, orders, deliveries |

No backend code was modified. Every screen reads and writes real data through existing endpoints.

---

## Getting started

```bash
# 1. backend (gateway on :5020, services on :5001-:5005)
cd backend
docker compose up -d postgres rabbitmq
./scripts/start-all.sh

# 2. frontend
cd frontend
corepack enable && corepack prepare pnpm@latest --activate   # if pnpm is missing
pnpm install
pnpm dev:customer        # :5173
pnpm dev:admin           # :5174
```

Quality gates, all currently green:

```bash
pnpm typecheck
pnpm lint
pnpm build
```

---

## Structure

```
frontend/
├── apps/
│   ├── customer-app/src/{app,features,layouts,lib,styles}
│   └── admin-app/src/{app,features,layouts,lib,styles}
├── packages/
│   ├── ui/           shadcn/ui primitives + the design system
│   ├── api-client/   axios instance, error type, query client
│   ├── auth/         token store, JWT decode, provider, route guards
│   ├── types/        DTOs and enums mirrored from the backend
│   ├── forms/        React Hook Form + Zod field wrappers, server-error mapping
│   ├── utils/        cn(), currency/date formatters
│   └── config/       shared vite/eslint/prettier/tsconfig presets
├── pnpm-workspace.yaml
└── tsconfig.base.json
```

Each feature owns its API module, hooks, components and pages:

```
features/<name>/
├── api/<name>.api.ts       typed request functions
├── hooks/use<Name>.ts      React Query hooks + mutations
├── pages/                  route components
└── components/             feature-local pieces
```

Package boundaries: apps may import packages, never the reverse. `api-client` depends on
`types`; `ui` depends on `utils`.

Both apps share one implementation of everything that is not app-specific:

- **`@locora/ui`** — the design system. Both apps symlink the same `packages/ui`, so a
  component or token is changed once.
- **`@locora/config`** — the Vite config factory, ESLint config, Prettier config and shared
  tsconfig. An app's `vite.config.ts` is three lines; its `eslint.config.js` is three lines.
- **`@locora/api-client`, `@locora/auth`, `@locora/forms`, `@locora/types`, `@locora/utils`**.

### On node_modules

pnpm installs once into `frontend/node_modules/.pnpm` and links each workspace package to it,
so `apps/*/node_modules` exist as small link trees, not duplicate installs — there is exactly
one copy of React and of every Radix package. Only `frontend/node_modules` holds real files.

---

## Design system

Tailwind CSS v4 (CSS-first `@theme`) with shadcn/ui components vendored into
`packages/ui`. Tokens live in `packages/ui/src/styles/tokens.css`: white and `#fafafa`
surfaces, `#e5e5e5` borders, an **orange** primary accent, neutral grays, `0.625rem`
radius and restrained shadows.

Every screen composes the shared components rather than re-implementing them:

`DashboardLayout` · `Sidebar` (collapsible, mobile drawer) · `Header` · `PageHeader` ·
`DataTable` · `SearchInput` · `StatusBadge` (merchant/order/delivery/open/availability) ·
`FormDialog` · `ConfirmDialog` · `EmptyState` · `LoadingState` · `ErrorState` ·
`Pagination` · `StatCard`

`cn()` from `@locora/utils` merges conditional classes.

---

## API integration

Both apps use one axios instance each, created from `@locora/api-client`, pointing at the
gateway.

### Requests are PascalCase, responses are camelCase

The services bind request bodies by property name, which is PascalCase, but serialise
responses as camelCase. Measured against the running stack:

```
POST /api/cart/items  {"productId":"…","quantity":1}  -> 400
POST /api/cart/items  {"ProductId":"…","Quantity":1}  -> 200
GET  /api/cart                                        -> {"id":…,"customerId":…}
```

`packages/api-client/src/serialization.ts` converts outgoing keys once, so no feature module
has to remember. Response types are camelCase.

### Errors

`ApiRequestError` carries `status`, `code`, `message` and field-level `details` from the
RFC 9457 ProblemDetails body. A **401 clears the session and redirects to `/login`**; a 403
surfaces the server message; validation errors are shown inline.

### Forms

Every form uses React Hook Form with a Zod schema in its feature's `schemas.ts`. Schemas mirror
the backend rules (required fields, length caps, `price > 0`), and `applyServerErrors` maps
ProblemDetails field keys onto inputs, so a rejected request is re-rendered against the exact
field the server names. `packages/forms` provides `TextField`, `FieldRow` and `FormError`.

### Development proxy

The gateway's CORS allow-list only contains `http://localhost:5173`, and the admin app must
not require a backend edit. Both Vite servers therefore proxy `/api` and `/health` to
`:5020`, so browser requests are same-origin and CORS never applies.

**Production:** both deployed origins must be added to `Cors:AllowedOrigins`, or the apps
served behind the same reverse proxy as the gateway.

---

## Authentication

There is **no OIDC provider in the backend** — Identity exposes a single
Development-only endpoint, `POST /api/identity/dev/token`. The login screens therefore
collect a subject identifier and a role, exchange them for a real JWT, and store it. The
token drives every request and the role claim drives navigation and route guards through
the same policies the services enforce.

The sign-in screen is labelled development-only in the UI. Swapping in an OIDC provider
replaces `features/auth/api/identity.api.ts` and the form, not the rest of the app.

---

## What is implemented

### Customer app

| Area | Route | APIs |
|---|---|---|
| Discovery | `/`, `/merchants` | merchants list with type filter and search |
| Catalog | `/stores/:storeId`, `/products/:id` | categories, products, product search, product |
| Cart | `/cart` | get, add, update quantity, remove, clear |
| Checkout | `/checkout` | place order |
| Orders | `/orders`, `/orders/:id` | my orders, detail, cancel, live delivery status and history timeline |

Browsing and the cart need no account: guests get a cart kept on the device, and it moves into
the server cart automatically when they sign in at checkout. Sign-in is required only to place
an order and to open your own orders.

Cart is single-store and the UI says so when the cart already holds another store's items.
Unavailable products cannot be added. Prices are never sent by the client — the server
computes them.

### Admin app

| Area | Route | APIs |
|---|---|---|
| Dashboard | `/` | per-store order aggregation, recent orders and deliveries |
| Merchants | `/merchants`, `/merchants/:id` | list, detail, create, edit |
| Stores | `/merchants/:id/stores`, `/stores/:id` | create, edit, detail, open/closed toggle |
| Catalog | `/catalog`, `/stores/:storeId/catalog` | categories and products: create, edit, availability toggle, delete |
| Orders | `/stores/:storeId/orders`, `/orders/:id` | store orders, confirm/reject/preparing/ready |
| Courier | `/courier` | register, availability, own deliveries |
| Deliveries | `/deliveries/:id` | detail, assign, pickup/in-transit/delivered/failed, history |

Navigation is role-aware: merchant sections require `merchant` (or `admin`), courier
sections require `courier` (or `admin`). Order transitions only enable the actions the
current status allows, mirroring the backend state machine.

---

## Deliberate omissions

These pages would have no backing endpoint, so they are not built rather than faked:

| Missing | Effect |
|---|---|
| `GET /api/couriers` (list) | Courier assignment takes a courier GUID, with an inline note |
| Courier profile detail | The courier page shows registration, availability and own deliveries |
| `GET /api/deliveries` (all) | Delivery views are scoped to the signed-in courier |
| `GET /api/orders` (all) | Orders are reached through a store |
| User profile | No endpoint; the merchant and courier records act as the profile |
| Merchant activation | Merchants are created `Pending` and nothing activates them, so the public list is empty until a merchant is active. The system is event-driven, so a delivery appears shortly after an order is placed. |

---

## Notes

- React Query owns every server read; there is no `useEffect` fetching.
- Cart quantity changes and item removal are optimistic, with rollback on failure.
- Loading uses skeletons (`Skeleton` in tables and card grids), not spinners.
- The delivery lookup on an order polls until the asynchronously created delivery arrives.
- Destructive actions are wrapped in `ConfirmDialog`.
- Tables collapse their secondary columns below `sm`, and the sidebar becomes a drawer
  below `md`.
