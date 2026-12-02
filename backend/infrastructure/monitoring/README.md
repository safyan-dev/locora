# Monitoring

OpenTelemetry is wired into every API host and the gateway. Traces are emitted to an OTLP
endpoint **only when one is configured**:

```json
"OpenTelemetry": { "Endpoint": "http://localhost:4317" }
```

Leave the endpoint empty (the default) and nothing is exported — the app runs without an
observability backend present.

## Running a collector

An optional `otel-collector` service is defined in `docker-compose.yml` behind the
`observability` profile:

```bash
docker compose --profile observability up -d
```

`otel-collector-config.yaml` receives OTLP on 4317 and forwards to a debug exporter so you
can see spans in the container logs. Point it at Jaeger, Tempo, or a vendor endpoint by
editing the exporters section.

## Not included by default

Grafana, Prometheus, and Jaeger are not part of the default stack. They are useful once
there is real traffic to inspect, and adding them now would cost more than it delivers.
Serilog writes structured console logs in the meantime.
