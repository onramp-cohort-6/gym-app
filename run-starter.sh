#!/usr/bin/env bash
# Starts gym-app locally (Linux/macOS): Postgres (docker) -> migrations -> API + client.
# One `dotnet run` starts both: Core.Api's SpaProxy launches the React dev server (Vite) from Core.Client.
# Run from anywhere; paths are relative to this script (repository root, client in Core.Client).
# The project has its OWN Postgres container on DB_PORT, so it never touches another project's database.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
CLIENT_DIR="$ROOT/Core.Client"

DB_CONTAINER=gym-app-postgres
DB_VOLUME=gym-app-pgdata
DB_PORT=5450
DB_NAME=mono-reactnet-db
DB_PASSWORD=123
API_URL=https://localhost:7125
FRONTEND_PORT=5273

# Inherited by "dotnet ef" and by the API.
export ConnectionStrings__CoreDb="Host=localhost;Port=${DB_PORT};Database=${DB_NAME};Username=postgres;Password=${DB_PASSWORD}"
export ASPNETCORE_ENVIRONMENT=Development
# ~/.dotnet is only a fallback: it may hold an older SDK than the dotnet already on PATH.
command -v dotnet >/dev/null 2>&1 || export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}" PATH="$HOME/.dotnet:$PATH"
export PATH="$PATH:$HOME/.dotnet/tools"

# macOS has no ss, and its netstat prints ports as "*.5450", so use lsof there.
port_busy() {
  if command -v ss >/dev/null 2>&1; then ss -ltn | grep -q ":$1 "
  else lsof -nP -iTCP:"$1" -sTCP:LISTEN >/dev/null 2>&1; fi
}
need() { command -v "$1" >/dev/null 2>&1 || { echo "Missing: $1"; exit 1; }; }
need docker; need dotnet; need npm; need curl  # npm: used by the client dev server
docker info >/dev/null 2>&1 || { echo "Docker is not running."; exit 1; }
dotnet ef --version >/dev/null 2>&1 || { echo "dotnet-ef is missing: dotnet tool install --global dotnet-ef"; exit 1; }

# Another project's API or client on these ports would be reused by mistake, so stop instead.
for p in 7125 5121 "$FRONTEND_PORT"; do
  port_busy "$p" && { echo "Port $p is already in use (another project, or this one already running). Stop it first."; exit 1; }
done

echo "== 1/3 Postgres ($DB_CONTAINER on port $DB_PORT)"
if docker ps --format '{{.Names}}' | grep -qx "$DB_CONTAINER"; then
  echo "Already running."
elif docker ps -a --format '{{.Names}}' | grep -qx "$DB_CONTAINER"; then
  docker start "$DB_CONTAINER" >/dev/null
else
  port_busy "$DB_PORT" && { echo "Port $DB_PORT is in use by something else."; exit 1; }
  docker run -d --name "$DB_CONTAINER" -p "${DB_PORT}:5432" -e POSTGRES_PASSWORD="$DB_PASSWORD" \
    -e POSTGRES_DB="$DB_NAME" -v "${DB_VOLUME}:/var/lib/postgresql/data" pgvector/pgvector:0.8.7-pg17-trixie >/dev/null
fi
for _ in $(seq 30); do docker exec "$DB_CONTAINER" pg_isready -U postgres >/dev/null 2>&1 && break; sleep 1; done
docker exec "$DB_CONTAINER" pg_isready -U postgres >/dev/null 2>&1 || { echo "Postgres did not become ready."; exit 1; }
docker exec "$DB_CONTAINER" psql -U postgres -tAc "SELECT 1 FROM pg_database WHERE datname='${DB_NAME}'" | grep -q 1 \
  || docker exec "$DB_CONTAINER" psql -U postgres -c "CREATE DATABASE \"${DB_NAME}\"" >/dev/null

echo "== 2/3 Migrations"
( cd "$ROOT" && dotnet ef database update --project Core.Infrastructure --startup-project Core.Api )

echo "== 3/3 API on $API_URL and client on port $FRONTEND_PORT (one dotnet run)"
# Job control gives the run its own process group, so one signal reaches dotnet run, the API and Vite.
set -m
( cd "$ROOT" && exec dotnet run --project Core.Api --launch-profile https ) &
API_PID=$!
trap 'kill -INT -- "-$API_PID" 2>/dev/null || true' EXIT INT TERM
for _ in $(seq 150); do
  [ "$(curl -sk -o /dev/null -w '%{http_code}' "$API_URL/health/ready" || true)" = 200 ] && break
  kill -0 "$API_PID" 2>/dev/null || { echo "The API stopped."; exit 1; }
  sleep 2
done
for _ in $(seq 150); do
  [ "$(curl -s -o /dev/null -w '%{http_code}' "http://localhost:${FRONTEND_PORT}/" || true)" = 200 ] && break
  kill -0 "$API_PID" 2>/dev/null || { echo "The API stopped."; exit 1; }
  sleep 2
done

cat <<MSG

gym-app is up:
  - app      -> http://localhost:${FRONTEND_PORT}   (opening ${API_URL} redirects here)
  - API      -> ${API_URL}   (Swagger: ${API_URL}/swagger)
  - database -> localhost:${DB_PORT} / ${DB_NAME} (container ${DB_CONTAINER})
Sign in as admin@example.com / Admin@1234 (you are asked to set a new email and password).
Ctrl+C stops the API and the client together. Stop the database with: docker stop ${DB_CONTAINER}
MSG
wait
