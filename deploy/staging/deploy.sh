#!/usr/bin/env bash
# Deploys one version to this stack, on the server. CI copies this file, the compose file and smoke.sh
# to <stack>/incoming/ and runs it; it can also be run by hand.
#
#   IMAGE_API=ghcr.io/...:tree-<hash> IMAGE_MIGRATOR=ghcr.io/...-migrator:tree-<hash> \
#     bash incoming/deploy.sh
#
# Order: pull -> back up the database -> run the migrator alone -> start the new API -> smoke test.
# A failed migration leaves the running version untouched. A failed start or smoke test puts the
# previous version back. Database migrations are NOT undone; the backup is how to go back that far.
#
# Optional: GHCR_USER and GHCR_TOKEN (only if the images are private), SMOKE_EMAIL and SMOKE_PASSWORD.
# Never add "set -x" here: it would print secrets into a public log.
set -euo pipefail
umask 077

INCOMING=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
STACK=$(dirname "$INCOMING")
NEW_API=${IMAGE_API:?set IMAGE_API}
NEW_MIGRATOR=${IMAGE_MIGRATOR:?set IMAGE_MIGRATOR}
# Values in the shell win over --env-file, so they must not stay set: a restore would reuse the new ones.
unset IMAGE_API IMAGE_MIGRATOR
KEEP_BACKUPS=${KEEP_BACKUPS:-5}

say() { printf '== %s\n' "$*"; }
fail() { printf 'DEPLOY FAILED: %s\n' "$*" >&2; exit 1; }

[ -f "$STACK/.env" ] || fail "$STACK/.env not found (copy .env.example and fill it in)"

# One deploy at a time, also against a run started by hand.
if command -v flock >/dev/null 2>&1; then
  exec 9>"$STACK/.deploy.lock"
  flock -n 9 || fail "another deploy is running"
fi

printf 'IMAGE_API=%s\nIMAGE_MIGRATOR=%s\n' "$NEW_API" "$NEW_MIGRATOR" > "$INCOMING/release.env"

# compose <compose file> <release file> <args...>
compose() {
  local file=$1 release=$2
  shift 2
  docker compose -f "$file" --project-directory "$STACK" \
    --env-file "$STACK/.env" --env-file "$release" "$@"
}
new() { compose "$INCOMING/docker-compose.staging.yml" "$INCOMING/release.env" "$@"; }
previous() { compose "$STACK/docker-compose.staging.yml" "$STACK/release.env" "$@"; }

smoke() {
  STACK_DIR="$STACK" COMPOSE_FILE_PATH="$1" RELEASE_FILE="$2" bash "$INCOMING/smoke.sh"
}

has_previous=false
if [ -f "$STACK/release.env" ] && [ -f "$STACK/docker-compose.staging.yml" ]; then
  has_previous=true
fi

if [ -n "${GHCR_TOKEN:-}" ]; then
  # A throwaway Docker config, so the token is not left on the server.
  DOCKER_CONFIG=$(mktemp -d)
  export DOCKER_CONFIG
  trap 'rm -rf "$DOCKER_CONFIG"' EXIT
  printf '%s' "$GHCR_TOKEN" | docker login ghcr.io -u "${GHCR_USER:?set GHCR_USER}" --password-stdin >/dev/null
fi

say "Pulling $NEW_API"
new pull --quiet migrate api || fail "could not pull the images; nothing changed"

say "Starting the database and Redis"
new up -d --wait db redis || fail "database or Redis did not start"

say "Backing up the database"
mkdir -p "$STACK/backups"
backup="$STACK/backups/pre-$(date -u +%Y%m%dT%H%M%SZ).dump"
# The user and database names come from the container's own environment, so no secret is read here.
new exec -T db sh -c 'pg_dump -Fc -U "$POSTGRES_USER" "$POSTGRES_DB"' > "$backup.partial" \
  || fail "backup failed; nothing changed"
[ -s "$backup.partial" ] || fail "backup is empty; nothing changed"
mv "$backup.partial" "$backup"
say "Backup: $backup"
# The backup taken before the last successful deploy of a new version is never rotated away, however many runs
# fail after it; KEEP_BACKUPS others are kept besides it. Until one deploy has succeeded, nothing is removed.
protected=$(cat "$STACK/backups/.last-successful" 2>/dev/null || true)
if [ -n "$protected" ]; then
  ls -1t "$STACK/backups"/pre-*.dump | { grep -vF "/$protected" || true; } | tail -n +"$((KEEP_BACKUPS + 1))" \
    | while IFS= read -r old; do rm -f "$old"; done
fi

say "Running database migrations"
new run --rm -T migrate </dev/null || fail "migration failed; the previous version is still running (backup: $backup)"

# Moves the version that now runs into place.
promote() {
  # Deploying the same version again keeps the older backup: it is the one from before that version's migrations.
  if ! grep -qxF "IMAGE_API=$NEW_API" "$STACK/release.env" 2>/dev/null \
    || [ ! -s "$STACK/backups/.last-successful" ]; then
    basename "$backup" > "$STACK/backups/.last-successful"
  fi
  cp "$INCOMING/docker-compose.staging.yml" "$STACK/docker-compose.staging.yml"
  cp "$INCOMING/smoke.sh" "$STACK/smoke.sh"
  cp "$INCOMING/deploy.sh" "$STACK/deploy.sh"
  cp "$INCOMING/release.env" "$STACK/release.env"
}

say "Starting the new API"
status=0
if new up -d --no-deps api; then
  smoke "$INCOMING/docker-compose.staging.yml" "$INCOMING/release.env" || status=$?
else
  status=1
fi

if [ "$status" -eq 0 ]; then
  promote
  say "Deployed $NEW_API"
  exit 0
fi

if [ "$has_previous" = true ]; then
  say "Restoring the previous version"
  previous up -d --no-deps api || fail "the new version failed AND the previous one did not start"
  SMOKE_HEALTH_ONLY=1 smoke "$STACK/docker-compose.staging.yml" "$STACK/release.env" \
    || fail "the new version failed AND the restored one is not healthy (backup: $backup)"
  fail "the new version failed its checks; the previous version is running again"
fi

# First deploy: there is nothing to restore. A healthy API with a failing sign-in (usually: the smoke
# account does not exist yet) is kept, so that the account can be created.
if [ "$status" -eq 2 ]; then
  promote
  fail "the API is healthy and left running, but the sign-in check failed"
fi
fail "the first deploy did not become healthy (backup: $backup)"
