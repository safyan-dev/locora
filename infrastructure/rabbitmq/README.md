# RabbitMQ

Used for asynchronous integration events between services.

The broker is provisioned here, but **no event bus implementation exists yet**. This phase
ships only:

- the `IEventBus` / `IIntegrationEvent` contracts in `Locora.SharedKernel`
- the container with the management UI
- a `rabbitmq` readiness health check in every service

`RabbitMqEventBus` arrives with the first real integration event, in a future
`backend/shared/Locora.BuildingBlocks.Messaging` project. See `docs/adr/0006-rabbitmq.md`.

## Access

Management UI: <http://localhost:15672> — credentials from `.env`
(`RABBITMQ_DEFAULT_USER` / `RABBITMQ_DEFAULT_PASS`, default `locora` / `locora_dev_password`).

AMQP endpoint: `amqp://locora:locora_dev_password@localhost:5672`

## Notes

- `rabbitmq.conf` is deliberately minimal. Exchanges, queues and bindings are declared by
  services (idempotently) when the event bus lands, not by the broker image.
- Persistent volume `locora-rabbitmq-data` keeps definitions across restarts.
