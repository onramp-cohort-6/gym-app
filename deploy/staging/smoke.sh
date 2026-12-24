#!/usr/bin/env bash
# Smoke test of a running stack. Creates no gym data and sends nothing: it reads two public routes,
# signs in with a test account, reads that account's permissions and signs out.
# (Signing in does create a session and an activity entry, and the first time an in-app
# "new device" notice for the test account.)
#
#   BASE_URL=https://stage.example.com SMOKE_EMAIL=smoke@example.com bash smoke.sh
#
# BASE_URL defaults to PUBLIC_URL from the stack's .env. A missing SMOKE_PASSWORD is asked for when
# run in a terminal, so it does not end up in the shell history.
# Exit codes: 0 ok, 1 not healthy, 2 healthy but sign-in or permissions failed.
# Never add "set -x" here: the output goes to a public log.
set -uo pipefail
umask 077

STACK_DIR=${STACK_DIR:-$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)}
COMPOSE_FILE_PATH=${COMPOSE_FILE_PATH:-$STACK_DIR/docker-compose.staging.yml}
RELEASE_FILE=${RELEASE_FILE:-$STACK_DIR/release.env}
WAIT_SECONDS=${SMOKE_WAIT_SECONDS:-120}
LOG_LINES=${SMOKE_LOG_LINES:-60}

# Reads one value from the stack's .env without printing or sourcing the file.
env_value() {
  [ -f "$STACK_DIR/.env" ] || return 0
  sed -n "s/^$1=//p" "$STACK_DIR/.env" | tail -n 1 | tr -d '\r' | sed -e 's/^"\(.*\)"$/\1/' -e "s/^'\(.*\)'$/\1/"
}

BASE_URL=${BASE_URL:-$(env_value PUBLIC_URL)}
BASE_URL=${BASE_URL%/}
[ -n "$BASE_URL" ] || { echo "Set BASE_URL (or PUBLIC_URL in $STACK_DIR/.env)." >&2; exit 1; }

tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT

# Removes secrets and personal data from log lines before they are printed.
mask() {
  local line key value
  local -a secrets=()
  for key in POSTGRES_PASSWORD JWT_KEY REDIS_PASSWORD SEED_ADMIN_EMAIL SEED_ADMIN_PASSWORD DATAPROTECTION_CERT_PASSWORD; do
    value=$(env_value "$key")
    [ -n "$value" ] && secrets+=("$value")
  done
  [ -n "${SMOKE_PASSWORD:-}" ] && secrets+=("$SMOKE_PASSWORD")
  while IFS= read -r line || [ -n "$line" ]; do
    for value in ${secrets[@]+"${secrets[@]}"}; do
      line=${line//"$value"/***}
    done
    printf '%s\n' "$line"
  done | sed -E \
    -e 's/eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]*/***token***/g' \
    -e 's/([Bb]earer )[A-Za-z0-9._~+\/=-]+/\1***/g' \
    -e 's/(([Pp]assword|[Pp]wd|[Ss]ecret|[Tt]oken|[Kk]ey|[Cc]ode)["'\'']?[[:space:]]*[=:][[:space:]]*["'\'']?)[^;,"'\''[:space:]]+/\1***/g' \
    -e 's/wsk_[A-Za-z0-9_-]+/wsk_***/g' \
    -e 's/[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}/***@***/g' \
    -e 's/([0-9]{1,3}\.){3}[0-9]{1,3}/*.*.*.*/g' \
    -e 's/([0-9a-fA-F]{0,4}:){4,}[0-9a-fA-F]{0,4}/****/g' \
    -e 's/\+[0-9]{8,15}/+***/g'
}

show_logs() {
  [ -f "$COMPOSE_FILE_PATH" ] && [ -f "$RELEASE_FILE" ] && command -v docker >/dev/null 2>&1 || return 0
  echo "---- last $LOG_LINES API log lines (secrets masked) ----" >&2
  docker compose -f "$COMPOSE_FILE_PATH" --project-directory "$STACK_DIR" \
    --env-file "$STACK_DIR/.env" --env-file "$RELEASE_FILE" \
    logs --no-log-prefix --tail "$LOG_LINES" api 2>&1 | mask >&2
  echo "---- end of log ----" >&2
}

die() {
  local code=$1
  shift
  printf 'SMOKE FAILED: %s\n' "$*" >&2
  show_logs
  exit "$code"
}

# status <path>: prints the HTTP status of a GET, 000 when there is no answer.
status() {
  curl -s -o /dev/null -w '%{http_code}' --max-time 10 "$BASE_URL$1" || true
}

deadline=$((SECONDS + WAIT_SECONDS))
while :; do
  ready=$(status /health/ready)
  settings=$(status /api/v1/settings)
  [ "$ready" = 200 ] && [ "$settings" = 200 ] && break
  [ "$SECONDS" -lt "$deadline" ] || die 1 "after ${WAIT_SECONDS}s: /health/ready $ready, /api/v1/settings $settings"
  sleep 5
done
echo "ok: /health/ready 200, /api/v1/settings 200"

[ "${SMOKE_HEALTH_ONLY:-}" = 1 ] && exit 0

if [ -z "${SMOKE_PASSWORD:-}" ] && [ -n "${SMOKE_EMAIL:-}" ] && [ -t 0 ]; then
  read -rsp "Password of the smoke account: " SMOKE_PASSWORD
  echo
fi
[ -n "${SMOKE_EMAIL:-}" ] && [ -n "${SMOKE_PASSWORD:-}" ] || die 2 "SMOKE_EMAIL and SMOKE_PASSWORD are not set"

json_escape() {
  local value=${1//\\/\\\\}
  printf '%s' "${value//\"/\\\"}"
}

# The password goes through stdin and the token through a config read from stdin, never the command line.
code=$(printf '{"identifier":"%s","password":"%s"}' "$(json_escape "$SMOKE_EMAIL")" "$(json_escape "$SMOKE_PASSWORD")" \
  | curl -s -o "$tmp/login" -c "$tmp/cookies" -w '%{http_code}' --max-time 30 \
      -H 'Content-Type: application/json' --data-binary @- "$BASE_URL/api/v1/auth/login" || true)
[ "$code" = 200 ] || die 2 "sign-in answered $code"
token=$(sed -n 's/.*"accessToken":"\([^"]*\)".*/\1/p' "$tmp/login")
[ -n "$token" ] || die 2 "sign-in returned no access token (does the test account have MFA on?)"
echo "ok: sign-in 200"

code=$(printf 'header = "Authorization: Bearer %s"\n' "$token" \
  | curl -s -K - -o /dev/null -w '%{http_code}' --max-time 30 "$BASE_URL/api/v1/permissions/mine" || true)

logout=$(curl -s -o /dev/null -w '%{http_code}' --max-time 30 -b "$tmp/cookies" \
  -H 'Content-Type: application/json' --data '{}' "$BASE_URL/api/v1/auth/logout" || true)

[ "$code" = 200 ] || die 2 "/api/v1/permissions/mine answered $code"
echo "ok: /api/v1/permissions/mine 200"
[ "$logout" = 200 ] || die 2 "sign-out answered $logout"
echo "ok: signed out"
