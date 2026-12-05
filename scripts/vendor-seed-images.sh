#!/usr/bin/env bash
# Downloads the curated seed photography into both apps' public folders.
# The manifest (slug -> Unsplash photo id) is the single source of truth for the images;
# Locora.Seed/ImageUrl.cs references the same slugs as local /img/seed/<slug>.jpg paths.
# Usage: scripts/vendor-seed-images.sh [target-dir]  (default: both apps)
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
TARGETS=("$@")
if (( ${#TARGETS[@]} == 0 )); then
  TARGETS=("$ROOT/frontend/apps/customer-app/public/img/seed" "$ROOT/frontend/apps/admin-app/public/img/seed")
fi

# slug | unsplash photo id (the part after photo- in images.unsplash.com URLs)
MANIFEST=(
  "garlic-bread|1573140247632-f8fd74997d5c"
  "tomato-soup|1629978444632-9f63ba0eff47"
  "bruschetta|1786918517795-c3abeee741c2"
  "margherita-pizza|1574071318508-1cdbab80d002"
  "chicken-burger|1568901346375-23c9450c58cd"
  "mushroom-risotto|1476124369491-e7addf5db371"
  "grilled-salmon|1467003909585-2f8a72700288"
  "still-water|1523362628745-0c100150b504"
  "lemonade|1551024709-8f23befc6f87"
  "chocolate-brownie|1606313564200-e75d5e30476c"
  "vine-tomatoes|1592924357228-91a4daadcfea"
  "baby-spinach|1576045057995-568f588f82fb"
  "avocados|1523049673857-eb18f1d7b578"
  "bananas|1571771894821-ce9b6c11b08e"
  "sourdough-loaf|1509440159596-0249088772ff"
  "croissants|1555507036-ab1f4038808a"
  "bagels|1775911189121-e8caae0f991b"
  "semi-skimmed-milk|1550583724-b2692b85b150"
  "greek-yoghurt|1488477181946-6428a0291777"
  "mature-cheddar|1486297678162-eb2a19b0a32d"
  "paracetamol-500mg|1584308666744-24d5c474f2ae"
  "ibuprofen-200mg|1587854692152-cbe660dbde88"
  "vitamin-c|1611080626919-7cf5a9dbab5b"
  "antiseptic-cream|1638609927040-8a7e97cd9d6a"
  "plasters|1609840534277-88833ef3ddeb"
  "hand-sanitiser|1608564348103-2b78891150cf"
  "digital-thermometer|1594790628624-9e563bea851d"
  "sleep-aid|1544787219-7f47ccb76574"
  "electrolyte-sachets|1545334894-9c7a7ccefaf8"
  "eye-drops|1671493235081-5842463637cd"
  "restaurant-cover-1|1517248135467-4c7edcad34c4"
  "restaurant-cover-2|1552566626-52f8b828add9"
  "restaurant-cover-3|1414235077428-338989a2e8c0"
  "restaurant-cover-4|1466978913421-dad2ebd01d17"
  "grocery-cover-1|1542838132-92c53300491e"
  "grocery-cover-2|1578916171728-46686eac8d58"
  "grocery-cover-3|1604719312566-8912e9227c6a"
  "grocery-cover-4|1583258292688-d0213dc5a3a8"
  "pharmacy-cover-1|1758573467057-955f803660a9"
  "pharmacy-cover-2|1576091160399-112ba8d25d1d"
  "pharmacy-cover-3|1631549916768-4119b2e5f926"
  "pharmacy-cover-4|1628771065117-74ccb5690668"
)

for target in "${TARGETS[@]}"; do
  mkdir -p "$target"
  for row in "${MANIFEST[@]}"; do
    slug="${row%%|*}"
    id="${row#*|}"
    curl -fsS -o "$target/$slug.jpg" "https://images.unsplash.com/photo-$id?auto=format&fit=crop&w=640&h=480&q=80"
  done
  echo "vendored ${#MANIFEST[@]} images -> $target"
done
