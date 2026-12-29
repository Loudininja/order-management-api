#!/usr/bin/env bash
set -euo pipefail

orders=http://localhost:5080
shipping=http://localhost:5081

for url in "$orders/health" "$shipping/health"; do
  curl --fail --silent --show-error --output /dev/null --retry 30 --retry-delay 2 --retry-all-errors "$url"
done

product=$(curl --fail --silent "$orders/products" | jq -r '.[0].id')
order=$(curl --fail --silent "$orders/orders" \
  -H 'Content-Type: application/json' \
  -d "{\"customerId\":\"$(cat /proc/sys/kernel/random/uuid)\",\"items\":[{\"productId\":\"$product\",\"quantity\":2}]}" |
  jq -r '.id')
curl --fail --silent -X POST "$orders/orders/$order/payment"
curl --fail --silent --show-error --retry 20 --retry-delay 1 --retry-all-errors "$shipping/shipments/$order" |
  jq -e '.status == "Preparing" and .units == 2'
