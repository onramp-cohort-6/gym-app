#!/usr/bin/env bash
# _common.sh - shared setup for the db-ops scripts. Not run directly.
#
# Targets (the PostgreSQL this repository can run):
#   dev      the container run-starter.sh / run-starter.bat starts (default name gym-app-postgres,
#            database mono-reactnet-db). Works from any directory.
#   compose  the `db` service of the root docker-compose.yml. Run from the repository root.
#   staging  the `db` service of deploy/staging/docker-compose.staging.yml, run ON THE STAGING SERVER from
#            the folder that holds docker-compose.staging.yml and .env. Owner approval required (see SKILL.md).
#
# No password is ever read or printed: every command runs inside the container as the database user.
set -euo pipefail

MODE=""; CONTAINER=""; SERVICE="db"; COMPOSE_FILE=""; DB_USER=""; DB_NAME=""; ENV_FILES=()

resolve_target() {
  case "$1" in
    dev)
      MODE=docker
      CONTAINER="${DEV_DB_CONTAINER:-gym-app-postgres}"
      DB_USER=postgres
      DB_NAME="${DEV_DB_NAME:-mono-reactnet-db}"
      ;;
    compose)
      MODE=compose
      COMPOSE_FILE=docker-compose.yml
      [ -f "$COMPOSE_FILE" ] || { echo "$COMPOSE_FILE not found in $(pwd) - run this from the repository root." >&2; exit 1; }
      DB_USER=postgres
      DB_NAME=mono-reactnet-db
      ;;
    staging)
      MODE=compose
      COMPOSE_FILE=docker-compose.staging.yml
      [ -f "$COMPOSE_FILE" ] || { echo "$COMPOSE_FILE not found in $(pwd) - run this on the staging server, in the folder that holds it." >&2; exit 1; }
      [ -f .env ] || { echo ".env not found in $(pwd)." >&2; exit 1; }
      # shellcheck disable=SC1091
      source .env
      [ -f release.env ] && ENV_FILES=(--env-file .env --env-file release.env)
      DB_USER="${POSTGRES_USER:-starter}"
      DB_NAME="${POSTGRES_DB:-starter}"
      ;;
    *)
      echo "Unknown target '$1' - must be dev, compose or staging." >&2
      exit 1
      ;;
  esac
}

# dbexec <command...>: run a command inside the database container (stdin is passed through).
dbexec() {
  if [ "$MODE" = docker ]; then
    docker exec -i "$CONTAINER" "$@"
  else
    docker compose -f "$COMPOSE_FILE" ${ENV_FILES[@]+"${ENV_FILES[@]}"} exec -T "$SERVICE" "$@"
  fi
}

backup_dir_for() {
  echo "${BACKUP_DIR:-$HOME/db-backups/gym-app/$1}"
}
