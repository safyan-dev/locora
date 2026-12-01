# Service dependency diagram

## Project references

Each service is a vertical slice of four projects. The rules are enforced by the project
graph — a violation is a compile error, not a code-review finding.

```mermaid
graph TD
    subgraph "Shared"
        SK["Locora.SharedKernel"]
    end

    subgraph "Per-service (×5: Identity, Merchant, Catalog, Order, Delivery)"
        DOM["Locora.X.Domain"]
        APP["Locora.X.Application"]
        INF["Locora.X.Infrastructure"]
        API["Locora.X.API"]
    end

    subgraph "Gateway"
        GW["Locora.ApiGateway"]
    end

    APP --> DOM
    APP --> SK
    INF --> APP
    INF --> DOM
    API --> APP
    API --> INF

    DOM -.->|"no references at all"| DOM

    GW -.->|"no project references"| SK
```

### Rules

| Project | May reference | Must not reference |
|---|---|---|
| `Locora.X.Domain` | nothing | Application, Infrastructure, API, SharedKernel, any package |
| `Locora.X.Application` | Domain, SharedKernel | Infrastructure, API, EF Core, ASP.NET Core |
| `Locora.X.Infrastructure` | Application, Domain | API |
| `Locora.X.API` | Application, Infrastructure | another service's projects |
| `Locora.SharedKernel` | DI abstractions only | any service, ASP.NET Core, EF Core |
| `Locora.ApiGateway` | nothing | every service project |

Because `Domain` has zero references and `SharedKernel` has no service knowledge, there is no
path from one service to another and no cycle is possible.

## Runtime dependencies

```mermaid
graph LR
    Client --> GW
    GW --> ID
    GW --> ME
    GW --> CA
    GW --> OR
    GW --> DE

    ID --> P[(PostgreSQL)]
    ME --> P
    CA --> P
    OR --> P
    DE --> P

    ID --> R[(RabbitMQ)]
    ME --> R
    CA --> R
    OR --> R
    DE --> R
```

Services never call each other synchronously at this stage. When they need to notify each
other, they publish integration events; ordering and fan-out are broker concerns, not caller
concerns.
