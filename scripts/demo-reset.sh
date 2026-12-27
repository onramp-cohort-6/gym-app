#!/usr/bin/env bash
# demo-reset.sh - puts the LOCAL dev database back to the demo starting point (S0.16).
# DESTRUCTIVE: drops the dev database, migrates it again and seeds the demo world. Everything added since is lost.
#
# Usage:
#   Seed__DemoPassword=... scripts/demo-reset.sh          # asks you to type the database name
#   Seed__DemoPassword=... scripts/demo-reset.sh --yes    # no question
#
# It only reaches a PostgreSQL container on this machine: the one run-starter.sh creates (start it first).
# Stop the API before running it. Back up first if you want to keep anything:
#   .claude/skills/db-ops/scripts/db-backup.sh dev
# Overrides (same names as db-ops): DEV_DB_CONTAINER, DEV_DB_NAME, DEV_DB_PORT, DEV_DB_PASSWORD, DEMO_RESET_API_PORT.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
CONTAINER="${DEV_DB_CONTAINER:-gym-app-postgres}"
DB_NAME="${DEV_DB_NAME:-mono-reactnet-db}"
DB_PORT="${DEV_DB_PORT:-5450}"
DB_PASSWORD="${DEV_DB_PASSWORD:-123}"
API_PORT="${DEMO_RESET_API_PORT:-5199}"

fail() { echo "$1" >&2; exit 1; }

YES=false
case "${1:-}" in
  "") ;;
  --yes) YES=true ;;
  *) fail "Usage: demo-reset.sh [--yes]" ;;
esac

command -v dotnet >/dev/null 2>&1 || export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}" PATH="$HOME/.dotnet:$PATH"
export PATH="$PATH:$HOME/.dotnet/tools"
for tool in docker dotnet curl; do command -v "$tool" >/dev/null 2>&1 || fail "Missing: $tool"; done
dotnet ef --version >/dev/null 2>&1 || fail "dotnet-ef is missing: dotnet tool install --global dotnet-ef"

# Checked before anything is dropped, so a missing password never leaves an empty database behind.
[ -n "${Seed__DemoPassword:-}" ] || fail "Set Seed__DemoPassword (it must meet the password policy). Nothing was touched."
[ "${#Seed__DemoPassword}" -ge 12 ] || fail "Seed__DemoPassword is shorter than 12 characters. Nothing was touched."
[[ "$DB_NAME" =~ ^[A-Za-z0-9_-]+$ && "$DB_NAME" != postgres ]] || fail "Refusing database name '$DB_NAME'."
docker exec "$CONTAINER" pg_isready -U postgres >/dev/null 2>&1 \
  || fail "Postgres container '$CONTAINER' is not running. Start it (run-starter.sh, or: docker start $CONTAINER)."
# A running API would keep cached rows and run jobs against the database while it is rebuilt.
for port in 7125 5121 "$API_PORT"; do
  if (exec 3<>"/dev/tcp/127.0.0.1/$port") 2>/dev/null; then fail "Port $port is in use. Stop the API first."; fi
done

if [ "$YES" != true ]; then
  echo "This DELETES the database '$DB_NAME' in container '$CONTAINER' and seeds the demo data again."
  read -r -p "Type the database name ($DB_NAME) to confirm: " confirm
  [ "$confirm" = "$DB_NAME" ] || fail "Confirmation text did not match - aborted, nothing was touched."
fi

export ConnectionStrings__CoreDb="Host=localhost;Port=${DB_PORT};Database=${DB_NAME};Username=postgres;Password=${DB_PASSWORD}"
export ASPNETCORE_ENVIRONMENT=Development
export Seed__DemoData=true

echo "== 1/4 Build"
dotnet build "$ROOT/Core.Api" --nologo -v quiet

echo "== 2/4 Drop and create '$DB_NAME'"
psql_admin() { docker exec "$CONTAINER" psql -U postgres -v ON_ERROR_STOP=1 -q -c "$1"; }
psql_admin "DROP DATABASE IF EXISTS \"$DB_NAME\" WITH (FORCE)"
psql_admin "CREATE DATABASE \"$DB_NAME\""

echo "== 3/4 Migrations"
( cd "$ROOT" && dotnet ef database update --no-build --project Core.Infrastructure --startup-project Core.Api )

echo "== 4/4 Demo data (the API starts, seeds and stops)"
LOG="$(mktemp)"
API_PID=""
stop_api() {
  if [ -n "$API_PID" ]; then
    kill -INT -- "-$API_PID" 2>/dev/null || true
    wait "$API_PID" 2>/dev/null || true
    API_PID=""
  fi
}
trap 'stop_api; rm -f "$LOG"' EXIT
trap 'exit 130' INT TERM
# Its own process group, so one signal stops dotnet run and the API it starts.
set -m
( cd "$ROOT" && exec dotnet run --no-build --no-launch-profile --project Core.Api --urls "http://localhost:${API_PORT}" ) >"$LOG" 2>&1 &
API_PID=$!
set +m
# The seed runs before the API listens, so a ready API has finished seeding.
ready=false
for _ in $(seq 150); do
  if [ "$(curl -s -o /dev/null -w '%{http_code}' "http://localhost:${API_PORT}/health/ready" || true)" = 200 ]; then ready=true; break; fi
  kill -0 "$API_PID" 2>/dev/null || break
  sleep 2
done
stop_api

if [ "$ready" != true ] || ! grep -q "Demo data ready" "$LOG"; then
  grep -E "Demo data|fail:|Unhandled" -A2 "$LOG" | tail -20 >&2 || true
  fail "The demo data was not seeded. The database '$DB_NAME' is migrated but may be incomplete; run this again."
fi
grep -E "Demo data ready|Demo booking" "$LOG" | sed 's/.*\[Message\]: //; s/^ *//' || true
echo "Demo reset done. Start the app with ./run-starter.sh"
