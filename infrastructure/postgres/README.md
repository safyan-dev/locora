# PostgreSQL

One container hosts five isolated databases — one per service. Separate containers
would be closer to production isolation but cost 5× the memory for the same guarantee.

## Databases

| Database | Owning role |
|---|---|
| `locora_identity` | `locora_identity_svc` |
| `locora_merchant` | `locora_merchant_svc` |
| `locora_catalog` | `locora_catalog_svc` |
| `locora_order` | `locora_order_svc` |
| `locora_delivery` | `locora_delivery_svc` |

Each role owns its database and the `public` schema within it. No role is granted
access to another service's database, so cross-service reads cannot happen at the
database layer even by accident.

## Why one instance

Database-per-service is enforced by **credentials and ownership**, not by the number of
processes. Splitting into five containers is a deployment detail that can be adopted later
without changing a single connection string shape.

## Reset

The init scripts run only on an empty data directory. To re-provision:

```bash
docker compose down -v
docker compose up -d postgres
```

## Connecting

```bash
psql "postgres://locora_identity_svc:locora_dev_password@localhost:5432/locora_identity"
```
