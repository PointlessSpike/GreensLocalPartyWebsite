#!/usr/bin/env bash
set -euo pipefail

cleanup() {
  docker compose down --remove-orphans >/dev/null 2>&1 || true
  rm -f .env
}
trap cleanup EXIT

cp .env.example .env
docker compose up --build -d

for attempt in $(seq 1 30); do
  if curl --fail --silent --show-error --insecure https://localhost/healthz >/dev/null; then
    echo "Compose smoke test passed."
    exit 0
  fi
  sleep 2
done

docker compose logs
echo "Compose smoke test failed: the HTTPS health endpoint did not become ready." >&2
exit 1
