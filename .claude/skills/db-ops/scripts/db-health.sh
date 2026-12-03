#!/usr/bin/env bash
# db-health.sh - liveness + connection count + database size for one target. Read-only.
#
# Usage: db-health.sh [dev|compose|staging]     (default: dev)
set -euo pipefail
DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=_common.sh
source "$DIR/_common.sh"

TARGET="${1:-dev}"
resolve_target "$TARGET"

printf '%-8s ' "$TARGET"
if dbexec pg_isready -U "$DB_USER" -d "$DB_NAME" >/dev/null 2>&1; then
  echo "healthy"
else
  echo "UNREACHABLE (is the container running? docker ps)"
  exit 1
fi

count=$(dbexec psql -U "$DB_USER" -d "$DB_NAME" -tAc "select count(*) from pg_stat_activity;" 2>/dev/null | tr -d '[:space:]')
size=$(dbexec psql -U "$DB_USER" -d "$DB_NAME" -tAc "select pg_size_pretty(pg_database_size(current_database()));" 2>/dev/null | tr -d '[:space:]')
echo "         active connections: ${count:-?}"
echo "         database size:      ${size:-?}"
