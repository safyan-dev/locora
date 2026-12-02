# Phase 2 — API & Authentication Audit

Written against the backend as it exists at `5804974` / `ae0d849`. Nothing here is invented; each
row was read from source.

---

## 1. Identity Service

| Method | Route | Auth | Request | Response |
|---|---|---|---|---|
| POST | `/api/identity/dev/token` | none | `{ subject, roles[], expiresInMinutes? }` | `{ accessToken, tokenType, expiresInSeconds }` |

That is the **entire** Identity surface. There is no `/.well-known/openid-configuration`, no
token endpoint for users, no userinfo, no logout, no revocation.

**OpenIddict is not present anywhere in the repository** — zero matches for `OpenIddict`,
`IdentityServer`, `AddOpenIdConnect` or `/.well-known`. Step 1 item 4 (authority, discovery URL,
client id, scopes, redirect URIs, logout) has nothing to document, and Step 2's "OIDC
Authorization Code Flow with PKCE" has no server to talk to.

The dev endpoint is Development-only and returns `404` otherwise.

### Token claims

```
sub        user identifier (guid string)
role       string[]  ("customer" | "merchant" | "courier" | "admin")
jti, iss ("locora"), aud ("locora-api"), nbf, exp
```

Roles come from the `role` claim. Each service maps them to policies: `Customer`, `Merchant`,
`Courier`, `Admin`.

---

## 2. Authorization per service

| Policy | Role | Applied to |
|---|---|---|
| `Customer` | customer | cart, own orders, cancel |
| `Merchant` | merchant | merchant/store/catalog writes, confirm/reject/preparing/ready |
| `Courier` | courier | courier availability, delivery transitions |
| `Admin` | admin | delivery assignment |

Anonymous: `GET /api/merchants`, `GET /api/merchants/{id}`, its stores, `GET /api/stores/{id}`,
categories, products, `GET /api/products/search`, `GET /api/products/{id}`.

Ownership is enforced server-side. A client-supplied id is never accepted as proof of ownership.

---

## 3. Endpoint inventory (36 routes)

**Merchant** — `POST/GET /api/merchants` · `GET /api/merchants/me` · `GET/PUT /api/merchants/{id}`
· `POST/GET /api/merchants/{id}/stores` · `GET/PUT /api/stores/{id}` · `PATCH /api/stores/{id}/status`

**Catalog** — `POST/GET /api/stores/{storeId}/categories` · `PUT/DELETE /api/categories/{id}` ·
`POST/GET /api/stores/{storeId}/products` · `GET /api/products/{id}` · `GET /api/products/search`
· `PUT /api/products/{id}` · `PATCH /api/products/{id}/availability` · `DELETE /api/products/{id}`

**Order** — `GET/POST/DELETE /api/cart` · `POST /api/cart/items` · `PATCH/DELETE /api/cart/items/{id}`
· `POST /api/orders` · `GET /api/orders/{id}` · `GET /api/orders/my` · `GET /api/stores/{storeId}/orders`
· `PATCH /api/orders/{id}/{confirm|reject|preparing|ready|cancel}`

**Delivery** — `POST /api/couriers` · `PATCH /api/couriers/me/availability` ·
`GET /api/couriers/me/deliveries` · `POST /api/deliveries` · `GET /api/deliveries/{id}` ·
`GET /api/orders/{orderId}/delivery` · `POST /api/deliveries/{id}/assign` ·
`PATCH /api/deliveries/{id}/{pickup|in-transit|delivered|failed}` · `GET /api/deliveries/{id}/history`

### Pagination

`GET /api/merchants/{id}/stores` and `GET /api/categories/{id}` return plain arrays. Paged
(returning `{ items, page, pageSize, totalCount, totalPages }`): `GET /api/merchants`,
`GET /api/stores/{id}/products`, `GET /api/products/search`, `GET /api/orders/my`,
`GET /api/stores/{storeId}/orders`.

### Filtering

`GET /api/stores/{storeId}/products?categoryId=&isAvailable=&page=&pageSize=`
`GET /api/products/search?storeId=&categoryId=&isAvailable=&search=&page=&pageSize=`

### Request casing (important)

Bodies bind **PascalCase**, responses are **camelCase**:

```
POST /api/cart/items {"productId":…}  -> 400
POST /api/cart/items {"ProductId":…}  -> 200
```

Handled once in `packages/api-client/src/serialization.ts`.

### Missing endpoints

No courier list, no courier profile read, no all-deliveries, no all-orders, no user profile, no
merchant activation. `POST /api/deliveries` exists but is superseded by the `order.placed` event.

---

## 4. Gateway routing

`/api/identity/*` → identity · `/api/merchants/*`, `/api/stores/*` → merchant ·
`/api/products/*`, `/api/categories/*`, `/api/stores/{id}/{categories,products}` → catalog ·
`/api/cart/*`, `/api/orders/*`, `/api/stores/{id}/orders` → order ·
`/api/couriers/*`, `/api/deliveries/*`, `/api/orders/{id}/delivery` → delivery.

Routes carry an explicit `Order` because the prefixes overlap. Paths are forwarded unchanged.

CORS allows only `http://localhost:5173`. Both apps therefore proxy through Vite rather than
calling the gateway cross-origin.

---

## 5. What already exists in the frontend

| Requirement | Status |
|---|---|
| Centralised HTTP client on the gateway | done — `packages/api-client` |
| Attach tokens, handle 401/403 | done — interceptor + `ApiRequestError` |
| Token expiration handling | done — session read/clear on expiry |
| Authenticated route protection | done — `RequireAuth`, `RequireRole` |
| Identity from token claims | done — `sub` and `role` decoded |
| TanStack Query configured | done — `createQueryClient()` |
| Typed models matching DTOs | done — `packages/types` |
| API calls organised by feature | done — `features/*/api` |
| Loading / error / empty / success states | done |
| Query invalidation after mutations | done |
| Env vars, no hardcoded tokens | done — `.env.example` |
| All 36 endpoints reachable through feature APIs | done — verified against the gateway |
| React Hook Form + Zod on every form | done — `packages/forms` + per-feature `schemas.ts` |
| Edit dialogs: merchant, store, category, product | done — one component per entity, create and edit share it |
| Server validation surfaced per field | done — `applyServerErrors` maps ProblemDetails to inputs |
| OIDC Authorization Code + PKCE | not applicable — no OIDC server exists |
| Create-delivery form | deliberately omitted — see below |

---

## 6. Deviations from the brief, and why

**OIDC.** The brief asks for Authorization Code Flow with PKCE against "the existing Identity
Provider". None exists. The agreed approach keeps the dev-token login, which already yields a
real JWT the services validate, real `role` claims, real 401/403 handling and real route guards.
`features/auth/api/identity.api.ts` is the only module that would change when a provider appears.

**Customer profile.** No endpoint returns one, so no profile page is built.

**Create-delivery form.** `POST /api/deliveries` exists but is administrative: deliveries are
created automatically from the `order.placed` event. A manual form would risk duplicate
deliveries, and there is no endpoint that lists which orders lack one, so the button would be
undiscoverable. Left out rather than shipped as a dead end.

**Pagination.** Five list endpoints are paged; two return plain arrays. The UI follows the
contract rather than assuming a uniform shape.

## 7. Forms

`packages/forms` holds `TextField`, `FieldRow` and `FormError`, plus `applyServerErrors`, which
maps the API's PascalCase ProblemDetails keys onto camelCase form fields. Each feature keeps its
schemas in `schemas.ts`:

- `customer-app/features/auth/schemas.ts` — login, checkout
- `admin-app/features/merchants/schemas.ts` — merchant, store, category, product, courier, delivery

Validation mirrors backend rules (required fields, length caps, `price > 0`). The backend stays
authoritative: a rejected request is re-rendered against the exact field the server names.

---

## 8. Verification notes

Two behaviours discovered while verifying against the running stack, both worth knowing before
extending either side:

**Request bodies bind case-insensitively.** `{"productId":…}` and `{"ProductId":…}` both bind;
the PascalCase rule in `packages/api-client` is convention, not a hard requirement. Responses are
always camelCase.

**Store ownership is event-driven.** Catalog and Order authorise store writes from a local
`owned_stores` projection fed by the merchant service's `merchant.store-created` event; product
data in Order comes from `catalog.product-created` / `-updated` / availability events. A mutation
on a store created moments ago can 403 until the event lands — clients should retry briefly.
Configuration fallbacks under `Catalog:StoreOwners` / `Order:StoreOwners` only cover the two
seeded stores.
