# High-level architecture

Locora is a single-repository microservices system. A React customer app talks only to an API
gateway; the gateway routes to five independently deployable services, each owning a private
PostgreSQL database. Services communicate asynchronously through RabbitMQ (broker provisioned;
event bus implementation is the next phase).

```mermaid
graph TB
    Client["React Customer App<br/>Vite · :5173"]

    subgraph Edge
        GW["API Gateway (YARP)<br/>:5020<br/>routing · CORS · rate limiting · correlation"]
    end

    subgraph Services
        ID["Identity<br/>:5001"]
        ME["Merchant<br/>:5002"]
        CA["Catalog<br/>:5003"]
        OR["Order<br/>:5004"]
        DE["Delivery<br/>:5005"]
    end

    subgraph Data
        IDDB[("locora_identity")]
        MEDB[("locora_merchant")]
        CADB[("locora_catalog")]
        ORDB[("locora_order")]
        DEDB[("locora_delivery")]
        MQ["RabbitMQ<br/>:5672 / :15672"]
    end

    Client -->|HTTPS| GW
    GW --> ID
    GW --> ME
    GW --> CA
    GW --> OR
    GW --> DE

    ID --> IDDB
    ME --> MEDB
    CA --> CADB
    OR --> ORDB
    DE --> DEDB

    ID -.->|integration events| MQ
    ME -.-> MQ
    CA -.-> MQ
    OR -.-> MQ
    DE -.-> MQ

    classDef edge fill:#1f3b2d,stroke:#2f9e6e,color:#e6e8ee
    classDef svc fill:#1a1f2b,stroke:#3a4356,color:#e6e8ee
    classDef data fill:#241f2b,stroke:#5a4a6b,color:#e6e8ee
    class GW edge
    class ID,ME,CA,OR,DE svc
    class IDDB,MEDB,CADB,ORDB,DEDB,MQ data
```

## Principles

1. **One database per service.** A service may only touch its own database. No shared schema,
   no cross-service joins, no shared `DbContext`.
2. **Gateway owns the edge.** CORS, rate limiting and routing live there. It contains no
   business logic.
3. **Independent deployability.** Every service builds, runs, scales and fails on its own.
4. **Contracts, not coupling.** Services share only technical abstractions from
   `Locora.SharedKernel` — never business types.
5. **Asynchronous by default** for cross-service workflows; synchronous only for reads the
   caller genuinely needs to block on.

## Request path

`Browser → Gateway (:5020) → service (:500x) → PostgreSQL`. Responses carry
`X-Correlation-Id`, which appears in every service log entry for that request.

## Current state

The service foundation is complete: service hosts, persistence wiring, health checks,
observability and routing. Domain models and endpoints are the next phase.
