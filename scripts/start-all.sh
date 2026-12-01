#!/bin/bash
# Starts all five Locora services and the API gateway for local development.
set -uo pipefail

BACKEND_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../backend" && pwd)"
LOG_DIR="${TMPDIR:-/tmp}/locora-logs"
mkdir -p "$LOG_DIR"

declare -a PIDS=()

start() {
  local name="$1"
  local project="$2"
  echo "starting $name"
  ASPNETCORE_ENVIRONMENT=Development nohup dotnet run \
    --project "$BACKEND_DIR/$project" --no-build -c Release \
    > "$LOG_DIR/$name.log" 2>&1 &
  PIDS+=("$!")
}

start identity services/Identity/Locora.Identity.API
start merchant services/Merchant/Locora.Merchant.API
start catalog  services/Catalog/Locora.Catalog.API
start order    services/Order/Locora.Order.API
start delivery services/Delivery/Locora.Delivery.API
start gateway  gateway/Locora.ApiGateway

echo "pids: ${PIDS[*]}"
echo "logs: $LOG_DIR"

wait_for() {
  local url="$1"
  local label="$2"
  for _ in $(seq 1 40); do
    if curl -s -m 2 -o /dev/null "$url"; then
      echo "OK   $label"
      return 0
    fi
    sleep 1
  done
  echo "FAIL $label"
  return 1
}

wait_for http://localhost:5020/health gateway
wait_for http://localhost:5001/health identity
wait_for http://localhost:5002/health merchant
wait_for http://localhost:5003/health catalog
wait_for http://localhost:5004/health order
wait_for http://localhost:5005/health delivery

printf '%s\n' "${PIDS[@]}" > "$LOG_DIR/pids.txt"
echo "all services up"
