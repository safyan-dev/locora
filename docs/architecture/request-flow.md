# Request flow

## A request through the gateway

```mermaid
sequenceDiagram
    autonumber
    participant B as Browser (React)
    participant G as API Gateway :5020
    participant S as Service :500x
    participant C as Correlation middleware
    participant D as PostgreSQL
    participant M as RabbitMQ

    B->>G: GET /api/identity/health (X-Correlation-Id optional)
    G->>G: CORS check · rate limit (100 req/min per IP)
    G->>G: YARP matches /api/identity/{**catch-all}
    G->>S: forward, path unchanged

    S->>C: request enters pipeline
    C->>C: reuse or generate correlation id
    C->>C: push into Serilog LogContext
    C->>S: continue

    S->>D: query (service-owned database only)
    D-->>S: rows
    S->>M: readiness probe (health endpoints only)
    M-->>S: ok
    S-->>G: 200 response + X-Correlation-Id
    G-->>B: 200 response, CORS headers applied
```

## Why the path is not rewritten

The gateway route is `/api/identity/{**catch-all}` and the Identity service maps the same
prefix. Nothing is stripped or rewritten in transit, which means:

- a path logged at the gateway matches the path logged in the service
- Swagger documents exactly what the gateway serves
- a service can be hit directly on its own port for debugging with identical paths

Path transforms are a common source of "works through the gateway, 404s directly" bugs. This
design removes the class of bug entirely.

## Error flow

```mermaid
sequenceDiagram
    autonumber
    participant B as Browser
    participant S as Service
    participant H as GlobalExceptionHandler
    participant L as Serilog

    S->>H: exception thrown
    alt ApplicationExceptionBase (expected failure)
        H->>H: map Error → ProblemDetails 400/404/409
        H->>L: log at Information/Warning
    else ValidationException (FluentValidation)
        H->>H: map failures → ProblemDetails 400 with errors[]
        H->>L: log at Information
    else Unexpected exception
        H->>H: ProblemDetails 500, generic detail
        H->>L: log at Error with full stack trace
    end
    H-->>B: RFC 9457 ProblemDetails {code, detail, traceId}
```

The browser client normalises `ProblemDetails` into a typed `ApiRequestError` so UI code never
inspects raw HTTP shapes. Internal exception messages are never leaked to the client on a 500.

## Health checks

| Endpoint | Meaning |
|---|---|
| `/health` | Process is up and serving requests |
| `/health/ready` | PostgreSQL reachable **and** RabbitMQ reachable |

Both are mapped at the service root and under its gateway prefix (`/api/<service>/health`), so
container probes and end-to-end routing checks use the same endpoint contract.
