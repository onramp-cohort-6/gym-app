#!/usr/bin/env bash
# Starts mono-reactnet-starter locally (Linux/macOS): Postgres (docker) -> migrations -> API -> client.
# Run from anywhere; paths are relative to this script (repository root, client in Core.Client).
# The project has its OWN Postgres container on DB_PORT, so it never touches another project's database.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
CLIENT_DIR="$ROOT/Core.Client"

DB_CONTAINER=mono-reactnet-postgres
DB_VOLUME=mono-reactnet-pgdata
DB_PORT=5450
DB_NAME=mono-reactnet-db
DB_PASSWORD=123
API_URL=https://localhost:7025
FRONTEND_PORT=5173

# Inherited by "dotnet ef" and by the API.
export ConnectionStrings__CoreDb="Host=localhost;Port=${DB_PORT};Database=${DB_NAME};Username=postgres;Password=${DB_PASSWORD}"
export ASPNETCORE_ENVIRONMENT=Development
[ -d "$HOME/.dotnet" ] && export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}" PATH="$HOME/.dotnet:$HOME/.dotnet/tools:$PATH"

port_busy() { (ss -ltn 2>/dev/null || netstat -ltn 2>/dev/null) | grep -q ":$1 "; }
need() { command -v "$1" >/dev/null 2>&1 || { echo "Missing: $1"; exit 1; }; }
need docker; need dotnet; need npm; need curl
docker info >/dev/null 2>&1 || { echo "Docker is not running."; exit 1; }
dotnet ef --version >/dev/null 2>&1 || { echo "dotnet-ef is missing: dotnet tool install --global dotnet-ef"; exit 1; }

# Another project's API or client on these ports would be reused by mistake, so stop instead.
for p in 7025 "$FRONTEND_PORT"; do
  port_busy "$p" && { echo "Port $p is already in use (another project, or this one already running). Stop it first."; exit 1; }
done

echo "== 1/4 Postgres ($DB_CONTAINER on port $DB_PORT)"
if docker ps --format '{{.Names}}' | grep -qx "$DB_CONTAINER"; then
  echo "Already running."
elif docker ps -a --format '{{.Names}}' | grep -qx "$DB_CONTAINER"; then
  docker start "$DB_CONTAINER" >/dev/null
else
  port_busy "$DB_PORT" && { echo "Port $DB_PORT is in use by something else."; exit 1; }
  docker run -d --name "$DB_CONTAINER" -p "${DB_PORT}:5432" -e POSTGRES_PASSWORD="$DB_PASSWORD" \
    -e POSTGRES_DB="$DB_NAME" -v "${DB_VOLUME}:/var/lib/postgresql/data" postgres:17-alpine >/dev/null
fi
for _ in $(seq 30); do docker exec "$DB_CONTAINER" pg_isready -U postgres >/dev/null 2>&1 && break; sleep 1; done
docker exec "$DB_CONTAINER" pg_isready -U postgres >/dev/null 2>&1 || { echo "Postgres did not become ready."; exit 1; }
docker exec "$DB_CONTAINER" psql -U postgres -tAc "SELECT 1 FROM pg_database WHERE datname='${DB_NAME}'" | grep -q 1 \
  || docker exec "$DB_CONTAINER" psql -U postgres -c "CREATE DATABASE \"${DB_NAME}\"" >/dev/null

echo "== 2/4 Migrations"
( cd "$ROOT" && dotnet ef database update --project Core.Infrastructure --startup-project Core.Api )

echo "== 3/4 API on $API_URL"
( cd "$ROOT" && dotnet run --project Core.Api --launch-profile https -- --urls "$API_URL" ) &
API_PID=$!
trap 'kill "$API_PID" ${CLIENT_PID:-} 2>/dev/null || true' EXIT INT TERM
for _ in $(seq 120); do
  [ "$(curl -sk -o /dev/null -w '%{http_code}' "$API_URL/health/ready" || true)" = 200 ] && break
  kill -0 "$API_PID" 2>/dev/null || { echo "The API stopped."; exit 1; }
  sleep 2
done

echo "== 4/4 Client on port $FRONTEND_PORT"
[ -d "$CLIENT_DIR/node_modules" ] || ( cd "$CLIENT_DIR" && npm ci --no-audit --no-fund )
( cd "$CLIENT_DIR" && npm run dev -- --port "$FRONTEND_PORT" ) &
CLIENT_PID=$!

cat <<MSG

mono-reactnet-starter is up:
  - app      -> http://localhost:${FRONTEND_PORT}
  - API      -> ${API_URL}   (Swagger: ${API_URL}/swagger)
  - database -> localhost:${DB_PORT} / ${DB_NAME} (container ${DB_CONTAINER})
Sign in as admin@example.com / Admin@1234 (you are asked to set a new email and password).
Ctrl+C stops the API and the client. Stop the database with: docker stop ${DB_CONTAINER}
MSG
wait
