#!/usr/bin/env bash
# Verifies the deployed Locora docker-compose stack end to end.
# Usage: scripts/verify-deployment.sh
set -uo pipefail

GATEWAY="${GATEWAY:-http://localhost:5020}"
IDENTITY_PORT="${IDENTITY_PORT:-5001}"
MERCHANT_PORT="${MERCHANT_PORT:-5002}"
CATALOG_PORT="${CATALOG_PORT:-5003}"
ORDER_PORT="${ORDER_PORT:-5004}"
DELIVERY_PORT="${DELIVERY_PORT:-5005}"
RUN_ID="$(date +%H%M%S)$RANDOM"
PASSWORD="verifypassword1"
PASS=0
FAIL=0

ok()   { PASS=$((PASS + 1)); echo "  PASS: $1"; }
fail() { FAIL=$((FAIL + 1)); echo "  FAIL: $1"; }

section() { printf '\n== %s ==\n' "$1"; }

compose() { docker compose -f docker-compose.yml "$@"; }

container_state() { docker inspect --format '{{.State.Status}}' "$1" 2>/dev/null; }
container_health() { docker inspect --format '{{if .State.Health}}{{.State.Health.Status}}{{end}}' "$1" 2>/dev/null; }

wait_healthy() {
  local name="$1" deadline
  deadline=$((SECONDS + 90))
  while ((SECONDS < deadline)); do
    if [[ "$(container_state "$name")" == "running" && "$(container_health "$name")" == "healthy" ]]; then
      return 0
    fi
    sleep 3
  done
  return 1
}

json_field() { python3 -c "import sys, json; data = json.load(sys.stdin); print(data$1)" 2>/dev/null; }

http_code() { curl -s -o /dev/null -w '%{http_code}' "$@"; }

json_post() {
  local url="$1" token="$2" body="$3"
  if [[ -n "$token" ]]; then
    curl -s -X POST "$url" -H "Content-Type: application/json" -H "Authorization: Bearer $token" -d "$body"
  else
    curl -s -X POST "$url" -H "Content-Type: application/json" -d "$body"
  fi
}

json_patch() {
  local url="$1" token="$2" body="$3"
  curl -s -X PATCH "$url" -H "Content-Type: application/json" -H "Authorization: Bearer $token" -d "$body"
}

register_user() {
  local email="$1" role="$2"
  json_post "$GATEWAY/api/identity/auth/register" "" \
    "{\"email\":\"$email\",\"password\":\"$PASSWORD\",\"displayName\":\"Verifier\",\"role\":\"$role\"}" |
    json_field "['accessToken']"
}

# Posts until the response carries an id: the ownership and catalog projections are fed by
# events, so a store created moments ago may not be manageable on the first attempt.
retry_json_id() {
  local url="$1" token="$2" body="$3" response="" id=""
  for _ in $(seq 1 10); do
    response=$(json_post "$url" "$token" "$body")
    id=$(echo "$response" | json_field "['id']")
    if [[ -n "$id" && "$id" != "None" ]]; then echo "$id"; return 0; fi
    sleep 2
  done
  echo ""
}

section "1. All services start with the documented configuration"
for name in locora-identity-api locora-merchant-api locora-catalog-api locora-order-api locora-delivery-api locora-gateway locora-postgres locora-rabbitmq; do
  if [[ "$(container_state "$name")" == "running" && "$(container_health "$name")" == "healthy" ]]; then
    ok "$name running and healthy"
  else
    fail "$name running and healthy (state=$(container_state "$name") health=$(container_health "$name"))"
  fi
done

section "2. Environment and service configuration"
if compose config -q 2>/dev/null; then ok "docker-compose.yml validates"; else fail "docker-compose.yml validates"; fi
for name in locora-identity-api locora-merchant-api locora-catalog-api locora-order-api locora-delivery-api; do
  db_var=$(docker inspect --format '{{range .Config.Env}}{{println .}}{{end}}' "$name" | grep -c "ConnectionStrings__.*Db=Host=postgres")
  mq_var=$(docker inspect --format '{{range .Config.Env}}{{println .}}{{end}}' "$name" | grep -c "ConnectionStrings__RabbitMq=amqp://")
  if ((db_var == 1 && mq_var == 1)); then ok "$name has database and broker configuration"; else fail "$name has database and broker configuration"; fi
done

section "3. Database migrations"
for svc in identity merchant catalog order delivery; do
  count=$(docker exec locora-postgres psql -U postgres -d "locora_$svc" -t -A -c \
    "SELECT count(*) FROM \"__EFMigrationsHistory\"" 2>/dev/null || echo 0)
  tables=$(docker exec locora-postgres psql -U postgres -d "locora_$svc" -t -A -c \
    "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public'" 2>/dev/null || echo 0)
  if ((count >= 1 && tables >= 2)); then
    ok "locora_$svc migrated ($count migrations, $tables tables)"
  else
    fail "locora_$svc migrated ($count migrations, $tables tables)"
  fi
done

section "4. RabbitMQ messaging topology"
exchange_count=$(docker exec locora-rabbitmq rabbitmqctl list_exchanges -q 2>/dev/null |
  grep -c "local-commerce.events" || true)
if ((exchange_count >= 2)); then ok "event and dead-letter exchanges exist"; else fail "event and dead-letter exchanges exist"; fi
for queue in delivery.order-placed delivery.order-ready delivery.store-addresses order.catalog-products order.store-ownership catalog.store-ownership external.integrations; do
  found=""
  for _ in $(seq 1 10); do
    if docker exec locora-rabbitmq rabbitmqctl list_queues -q name 2>/dev/null | grep -q "^$queue\$"; then
      found=yes
      break
    fi
    sleep 2
  done
  if [[ "$found" == "yes" ]]; then ok "queue $queue exists"; else fail "queue $queue exists"; fi
done
bindings=$(docker exec locora-rabbitmq rabbitmqctl list_bindings -q 2>/dev/null |
  grep -c "local-commerce.events" || true)
if ((bindings >= 10)); then ok "routing-key bindings initialized ($bindings)"; else fail "routing-key bindings initialized ($bindings)"; fi

section "5. Services reach their own databases and dependencies"
for name in locora-identity-api locora-merchant-api locora-catalog-api locora-order-api locora-delivery-api; do
  case "$name" in
    locora-identity-api) port=$IDENTITY_PORT ;;
    locora-merchant-api) port=$MERCHANT_PORT ;;
    locora-catalog-api) port=$CATALOG_PORT ;;
    locora-order-api) port=$ORDER_PORT ;;
    locora-delivery-api) port=$DELIVERY_PORT ;;
  esac
  body=$(curl -s "http://localhost:$port/health/ready")
  code=$(http_code "http://localhost:$port/health/ready")
  if [[ "$code" == 200 && "$body" == *"Healthy"* ]]; then ok "$name readiness includes postgres and rabbitmq"; else fail "$name readiness (HTTP $code)"; fi
done

section "6. API Gateway routes to the correct services"
for route in "/api/identity/health" "/api/products/search" "/api/merchants" "/api/couriers"; do
  code=$(http_code "$GATEWAY$route")
  if [[ "$code" == 200 || "$code" == 401 ]]; then ok "gateway routes $route (HTTP $code)"; else fail "gateway routes $route (HTTP $code)"; fi
done

section "7. Identity authentication in the deployed environment"
CUSTOMER_EMAIL="deploy-customer-$RUN_ID@locora.test"
CUSTOMER_TOKEN=$(register_user "$CUSTOMER_EMAIL" "customer")
if [[ -n "$CUSTOMER_TOKEN" && "$CUSTOMER_TOKEN" != "None" ]]; then ok "customer registration returns a token"; else fail "customer registration returns a token"; fi
LOGIN_TOKEN=$(curl -s -X POST "$GATEWAY/api/identity/auth/login" -H "Content-Type: application/json" \
  -d "{\"email\":\"$CUSTOMER_EMAIL\",\"password\":\"$PASSWORD\"}" | json_field "['accessToken']")
if [[ -n "$LOGIN_TOKEN" && "$LOGIN_TOKEN" != "None" ]]; then ok "login returns a token"; else fail "login returns a token"; fi
cart_code=$(http_code -H "Authorization: Bearer $LOGIN_TOKEN" "$GATEWAY/api/cart")
if [[ "$cart_code" == 204 ]]; then ok "authenticated request accepted through the gateway"; else fail "authenticated request accepted through the gateway (HTTP $cart_code)"; fi
anon_code=$(http_code "$GATEWAY/api/cart")
if [[ "$anon_code" == 401 ]]; then ok "anonymous request rejected (HTTP 401)"; else fail "anonymous request rejected (HTTP $anon_code)"; fi

section "8. Health checks report readiness and availability"
for name in locora-identity-api locora-merchant-api locora-catalog-api locora-order-api locora-delivery-api; do
  case "$name" in
    locora-identity-api) port=$IDENTITY_PORT ;;
    locora-merchant-api) port=$MERCHANT_PORT ;;
    locora-catalog-api) port=$CATALOG_PORT ;;
    locora-order-api) port=$ORDER_PORT ;;
    locora-delivery-api) port=$DELIVERY_PORT ;;
  esac
  live=$(http_code "http://localhost:$port/health")
  ready=$(http_code "http://localhost:$port/health/ready")
  if [[ "$live" == 200 && "$ready" == 200 ]]; then ok "$name /health and /health/ready return 200"; else fail "$name /health ($live) /health/ready ($ready)"; fi
done
gw_live=$(http_code "$GATEWAY/health")
if [[ "$gw_live" == 200 ]]; then ok "gateway /health returns 200"; else fail "gateway /health returns $gw_live"; fi

section "9. Services recover after container restart"
compose restart locora-catalog-api > /dev/null 2>&1
if wait_healthy locora-catalog-api; then ok "catalog-api restarted and healthy"; else fail "catalog-api restarted and healthy"; fi
search_code=$(http_code "$GATEWAY/api/products/search")
if [[ "$search_code" == 200 ]]; then ok "catalog serves requests after restart"; else fail "catalog serves requests after restart (HTTP $search_code)"; fi

section "10. Persistent data survives container restarts"
compose restart postgres > /dev/null 2>&1
if wait_healthy locora-postgres; then ok "postgres restarted and healthy"; else fail "postgres restarted and healthy"; fi
survivor=""
for _ in $(seq 1 5); do
  survivor=$(curl -s -X POST "$GATEWAY/api/identity/auth/login" -H "Content-Type: application/json" \
    -d "{\"email\":\"$CUSTOMER_EMAIL\",\"password\":\"$PASSWORD\"}" | json_field "['accessToken']")
  if [[ -n "$survivor" && "$survivor" != "None" ]]; then break; fi
  sleep 3
done
if [[ -n "$survivor" && "$survivor" != "None" ]]; then ok "registered account survives a database restart"; else fail "registered account survives a database restart"; fi
compose restart rabbitmq > /dev/null 2>&1
if wait_healthy locora-rabbitmq; then ok "rabbitmq restarted and healthy"; else fail "rabbitmq restarted and healthy"; fi
exchange_count=$(docker exec locora-rabbitmq rabbitmqctl list_exchanges -q 2>/dev/null | grep -c "local-commerce.events" || true)
if ((exchange_count >= 2)); then ok "durable topology survives a broker restart"; else fail "durable topology survives a broker restart"; fi

section "11. Logs and traces are accessible"
for _ in $(seq 1 3); do http_code "$GATEWAY/api/products/search" > /dev/null; done
if docker logs locora-order-api --since 10m 2>&1 |
  grep -E "HTTP [A-Z]+ /.* responded" |
  grep -qE "[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}"; then
  ok "service logs carry the correlation id"
else
  fail "service logs carry the correlation id"
fi
compose --profile observability up -d otel-collector > /dev/null 2>&1
if [[ "$(container_state locora-otel-collector)" == "running" ]]; then
  ok "otel collector runs under the observability profile"
else
  fail "otel collector runs under the observability profile"
fi

section "12. Complete customer-to-delivery workflow through the gateway"
MERCHANT_EMAIL="deploy-merchant-$RUN_ID@locora.test"
ADMIN_EMAIL="deploy-admin-$RUN_ID@locora.test"
COURIER_EMAIL="deploy-courier-$RUN_ID@locora.test"
MERCHANT_TOKEN=$(register_user "$MERCHANT_EMAIL" "merchant")
ADMIN_TOKEN=$(register_user "$ADMIN_EMAIL" "admin")
COURIER_TOKEN=$(register_user "$COURIER_EMAIL" "courier")

merchant_response=$(json_post "$GATEWAY/api/merchants" "$MERCHANT_TOKEN" \
  '{"name":"Deploy Verification Kitchen","description":"Deployment verification","merchantType":1,"email":"deploy-kitchen@locora.test","phoneNumber":"+15550001","imageUrl":"https://images.unsplash.com/photo-1552566626-52f8b828add9?auto=format&fit=crop&w=640&h=480&q=80"}')
MERCHANT_ID=$(echo "$merchant_response" | json_field "['id']")
if [[ -n "$MERCHANT_ID" && "$MERCHANT_ID" != "None" ]]; then ok "merchant created"; else fail "merchant created ($merchant_response)"; fi

status_response=$(json_patch "$GATEWAY/api/merchants/$MERCHANT_ID/status" "$ADMIN_TOKEN" '{"status":2}')
if echo "$status_response" | grep -q '"status":2'; then ok "admin activates the merchant"; else fail "admin activates the merchant"; fi

STORE_ID=$(json_post "$GATEWAY/api/merchants/$MERCHANT_ID/stores" "$MERCHANT_TOKEN" \
  '{"name":"Deploy Branch","address":"1 Gateway Way","latitude":null,"longitude":null}' | json_field "['id']")
if [[ -n "$STORE_ID" && "$STORE_ID" != "None" ]]; then ok "store created under the merchant"; else fail "store created under the merchant"; fi

# A new storefront starts closed; the merchant opens it, which also publishes
# store.activated so the order and delivery projections learn the store is tradeable.
OPEN_CODE=$(http_code -X PATCH -H "Content-Type: application/json" -H "Authorization: Bearer $MERCHANT_TOKEN" \
  -d '{"isOpen":true}' "$GATEWAY/api/stores/$STORE_ID/status")
if [[ "$OPEN_CODE" == 200 ]]; then ok "merchant opens the store"; else fail "merchant opens the store (HTTP $OPEN_CODE)"; fi

CATEGORY_ID=$(retry_json_id "$GATEWAY/api/stores/$STORE_ID/categories" "$MERCHANT_TOKEN" \
  '{"name":"Deploy Mains","description":null}')
if [[ -n "$CATEGORY_ID" && "$CATEGORY_ID" != "None" ]]; then ok "category created"; else fail "category created"; fi

PRODUCT_ID=$(retry_json_id "$GATEWAY/api/stores/$STORE_ID/products" "$MERCHANT_TOKEN" \
  "{\"categoryId\":\"$CATEGORY_ID\",\"name\":\"Deploy Pizza\",\"description\":\"Deployment verification\",\"price\":12.50,\"imageUrl\":\"https://images.unsplash.com/photo-1574071318508-1cdbab80d002?auto=format&fit=crop&w=640&h=480&q=80\"}")
if [[ -n "$PRODUCT_ID" && "$PRODUCT_ID" != "None" ]]; then ok "product created"; else fail "product created"; fi

CUSTOMER_TOKEN=$(register_user "deploy-shopper-$RUN_ID@locora.test" "customer")

# The cart depends on the open-store projection, which is fed by events: retry until the
# storefront is tradeable.
CART_CODE=""
for _ in $(seq 1 10); do
  CART_CODE=$(http_code -X POST -H "Content-Type: application/json" -H "Authorization: Bearer $CUSTOMER_TOKEN" \
    -d "{\"productId\":\"$PRODUCT_ID\",\"quantity\":2}" "$GATEWAY/api/cart/items")
  if [[ "$CART_CODE" == 200 ]]; then break; fi
  sleep 2
done
if [[ "$CART_CODE" == 200 ]]; then ok "customer fills the cart"; else fail "customer fills the cart (HTTP $CART_CODE)"; fi

ORDER_RESPONSE=$(json_post "$GATEWAY/api/orders" "$CUSTOMER_TOKEN" \
  '{"deliveryAddress":"9 Deployment St","customerNotes":"Ring twice","deliveryFee":2.99}')
ORDER_ID=$(echo "$ORDER_RESPONSE" | json_field "['id']")
ORDER_NUMBER=$(echo "$ORDER_RESPONSE" | json_field "['orderNumber']")
if [[ -n "$ORDER_ID" && "$ORDER_ID" != "None" ]]; then ok "order placed (number $ORDER_NUMBER)"; else fail "order placed ($ORDER_RESPONSE)"; fi

# The delivery service consumes order.placed and creates the delivery.
DELIVERY_ID=""
for _ in $(seq 1 40); do
  DELIVERY_RESPONSE=$(curl -s -H "Authorization: Bearer $CUSTOMER_TOKEN" "$GATEWAY/api/orders/$ORDER_ID/delivery")
  DELIVERY_ID=$(echo "$DELIVERY_RESPONSE" | json_field "['id']")
  if [[ -n "$DELIVERY_ID" && "$DELIVERY_ID" != "None" ]]; then break; fi
  sleep 1
done
if [[ -n "$DELIVERY_ID" && "$DELIVERY_ID" != "None" ]]; then
  ok "delivery service created the delivery for the placed order"
else
  fail "delivery service created the delivery for the placed order"
fi

json_post "$GATEWAY/api/couriers" "$COURIER_TOKEN" '{"name":"Deploy Rider","phoneNumber":"+15550009"}' > /dev/null
COURIER_ID=$(curl -s -H "Authorization: Bearer $COURIER_TOKEN" "$GATEWAY/api/couriers/me" | json_field "['id']")
ASSIGN_CODE=$(http_code -X POST -H "Content-Type: application/json" -H "Authorization: Bearer $ADMIN_TOKEN" \
  -d "{\"courierId\":\"$COURIER_ID\"}" "$GATEWAY/api/deliveries/$DELIVERY_ID/assign")
if [[ "$ASSIGN_CODE" == 200 ]]; then ok "courier assigned"; else fail "courier assigned (HTTP $ASSIGN_CODE)"; fi

PICKUP_CODE=$(http_code -X PATCH -H "Authorization: Bearer $COURIER_TOKEN" "$GATEWAY/api/deliveries/$DELIVERY_ID/pickup")
TRANSIT_CODE=$(http_code -X PATCH -H "Authorization: Bearer $COURIER_TOKEN" "$GATEWAY/api/deliveries/$DELIVERY_ID/in-transit")
COMPLETE_CODE=$(http_code -X PATCH -H "Authorization: Bearer $COURIER_TOKEN" "$GATEWAY/api/deliveries/$DELIVERY_ID/delivered")
if [[ "$PICKUP_CODE" == 200 && "$TRANSIT_CODE" == 200 && "$COMPLETE_CODE" == 200 ]]; then
  ok "courier completes pickup, transit and delivery"
else
  fail "courier completes pickup ($PICKUP_CODE), transit ($TRANSIT_CODE), delivery ($COMPLETE_CODE)"
fi

FINAL_STATUS=$(curl -s -H "Authorization: Bearer $CUSTOMER_TOKEN" "$GATEWAY/api/orders/$ORDER_ID/delivery" | json_field "['status']")
if [[ "$FINAL_STATUS" == "5" ]]; then
  ok "customer sees the delivered status"
else
  fail "customer sees the delivered status (status $FINAL_STATUS)"
fi

# Traces: the collector must have received spans, including the asynchronous messaging
# activities, from the traffic generated above.
sleep 10
publish_spans=$(docker logs locora-otel-collector 2>&1 | grep -c "messaging publish" || true)
consume_spans=$(docker logs locora-otel-collector 2>&1 | grep -c "messaging consume" || true)
if ((publish_spans >= 1 && consume_spans >= 1)); then
  ok "traces received by the otel collector (publish and consume spans)"
else
  fail "traces received by the otel collector (publish and consume spans)"
fi

printf '\n== Summary ==\n'
echo "PASS: $PASS  FAIL: $FAIL"
((FAIL == 0)) && echo "DEPLOYMENT VERIFICATION: OK" || echo "DEPLOYMENT VERIFICATION: FAILURES PRESENT"
exit $((FAIL > 0 ? 1 : 0))
