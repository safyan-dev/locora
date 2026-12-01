# ADR-0005: YARP as the API gateway

- **Status:** Accepted
- **Date:** 2026-12-01

## Context

The React client needs one origin to talk to, while five services each expose their own host
and port. The edge also needs CORS, rate limiting and a single place to add authentication
later. The gateway must not become a second, hidden application layer.

Options were YARP, Ocelot, a managed cloud gateway, or no gateway at all.

## Decision

Use **YARP (Yet Another Reverse Proxy) 2.3** in a dedicated `Locora.ApiGateway` project, with
routes and clusters defined entirely in `appsettings.json`.

```
/api/identity/{**catch-all}  → identity  → http://locora-identity-api:8080/
/api/merchants/{**catch-all} → merchant  → http://locora-merchant-api:8080/
/api/catalog/{**catch-all}   → catalog   → http://locora-catalog-api:8080/
/api/orders/{**catch-all}    → order     → http://locora-order-api:8080/
/api/delivery/{**catch-all}  → delivery  → http://locora-delivery-api:8080/
```

## Key detail: no path transforms

Each service owns its own `api/<service>` prefix, so the gateway forwards the path **unchanged**.
This eliminates a whole class of bugs where a route works through the gateway and 404s when a
service is called directly, and it keeps Swagger documents truthful.

## Why YARP

- First-party Microsoft, built on ASP.NET Core — no separate runtime to learn or operate.
- Configuration-driven: routes live in JSON and are overridable by environment variables,
  which is exactly what Compose needs.
- Extensible in C# when routing stops being enough (custom transforms, auth policies).
- Actively maintained and used by Microsoft's own products.

## Consequences

**Positive**
- One origin for the client — no CORS per service, no client-side service discovery.
- Rate limiting, CORS and correlation live in exactly one place.
- Service addresses are configuration, so container and local runs differ only by env vars.
- Adding JWT validation at the edge later is a single policy change.

**Negative**
- One more process to run, monitor and keep healthy.
- A potential single point of failure — accepted for now; mitigated by the gateway holding no
  state, so instances can be added behind a load balancer when traffic requires it.
- Enthusiastic gateway logic turns a proxy into a second application layer. Guarded by rule:
  **no business logic in the gateway, ever.**

## What is deliberately absent

- **Authentication logic.** Identity issues and validates tokens; the gateway forwards the
  `Authorization` header untouched. Edge validation arrives when there are protected endpoints.
- **Response aggregation.** No BFF composition. The client calls what it needs.
- **Service discovery.** Static configuration is correct at this scale.

## Alternatives considered

| Option | Why not |
|---|---|
| Ocelot | Actively maintained but heavier configuration model and less aligned with ASP.NET Core internals |
| Managed cloud gateway | Cloud-specific; the project must run locally in Docker |
| No gateway (client calls services) | Requires per-service CORS, exposes topology, spreads rate limiting |
| Nginx / Envoy | Excellent proxies, but routing configuration in C# gives typed tests and env-var overrides for free |
