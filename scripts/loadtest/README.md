# Load and concurrency test

`loadtest.mjs` hammers a **local** instance of the app and checks that it never answers 5xx under load, that rate
limits answer 429, that nothing is processed twice, and that the account lockout counts exactly. It needs only
Node 20+ (built-in `fetch`); nothing is added to the repository's dependencies. Never point it at a host you do
not own: it creates users, sends notifications and locks accounts.

Written for Plan.md Phase 19 item 13; the results are in `docs/security-checkup.md`.

## What it checks

`MODE=limits` (server with the **default** rate limits; takes about 6 minutes, most of it waiting for fixed windows):

- 60 parallel wrong-password logins: the first window budget reaches the handler (401), the rest are 429.
- Anonymous invite probing, forgot/reset password, verify-email and MFA reset request: no 5xx, 429 once the shared
  `auth` budget is spent.
- `mfa/verify` (5 per minute per IP) and `mfa/send-code` (3 per 5 minutes per IP): exact ceilings.
- `notifications/send`: the `outbound-send` ceiling (30 per minute per IP).
- API-key failure throttle: 401 first, 429 after 20 failures per minute per IP, one generic 401 body.

`MODE=logic` (server with the `auth` and `outbound-send` limits raised; takes about 4 minutes):

1. 200 valid logins, 25 at a time.
2. Wrong-password bursts: 9 parallel wrong attempts leave the account usable (no over-counting), 10 and 30 lock it
   (no lost counts), every wrong attempt is a 401.
3. One refresh token redeemed 30 times in parallel: exactly one 200; the winner's new token keeps working; a replay
   after the 10 s grace window is refused and revokes every session; 40 sessions rotating 8 times in parallel.
4. 200 notification sends, 25 at a time: all accepted, distinct ids, the sent list grows by exactly that number.
5. Invite accept (needs `PSQL_CMD`): one planted token redeemed 20 times in parallel, for a new and for an existing
   account: exactly one success, no 5xx, one user and one membership.
6. API keys: 40 parallel creates never exceed 25 active keys; a valid key under 500 requests at 50 in parallel only
   answers 200 or 429; revoking in parallel; a revoked key is refused at once.
7. One-time-code endpoints (forgot/reset password, verify e-mail, MFA reset request) with the e-mail service
   inactive: refused, never a 5xx.
8. TOTP enrolment, then one challenge redeemed 5 times in parallel and one recovery code redeemed against 5
   challenges in parallel: exactly one success each.
9. About 20 s of mixed authenticated reads at 40 in parallel.

## Running it against the Docker Compose stack

Use your own project name and port so nothing clashes with other containers, and generate every secret yourself
(none of these values belongs in git):

```bash
# 1. .env outside the repository (POSTGRES_PASSWORD letters/digits only), a compose override that does not publish the
#    database port and passes the limits through:
cat > override.yml <<'EOF'
name: loadtest
services:
  db:
    ports: !reset []
  app:
    environment:
      RateLimiting__Auth__PermitLimit: ${AUTH_LIMIT:-10}
      RateLimiting__OutboundSend__PermitLimit: ${OUTBOUND_LIMIT:-30}
EOF
# .env needs: POSTGRES_PASSWORD, JWT_KEY, SEED_ADMIN_PASSWORD, APP_PORT=5399, SWAGGER_ENABLED=true

# 2. limits run: default limits
docker compose -p loadtest --env-file .env -f docker-compose.yml -f override.yml up --build -d
BASE_URL=http://localhost:5399 SEED_ADMIN_PASSWORD=<the seed password> MODE=limits node scripts/loadtest/loadtest.mjs

# 3. logic run: raise the limits, recreate the app container (same database)
AUTH_LIMIT=100000 OUTBOUND_LIMIT=100000 docker compose -p loadtest --env-file .env -f docker-compose.yml -f override.yml up -d app
BASE_URL=http://localhost:5399 MODE=logic \
  PSQL_CMD="docker exec -i loadtest-db-1 psql -U postgres -d mono-reactnet-db -v ON_ERROR_STOP=1 -tA" \
  node scripts/loadtest/loadtest.mjs

# 4. clean up
docker compose -p loadtest --env-file .env -f docker-compose.yml -f override.yml down -v
```

`docker compose` may be used with `AUTH_LIMIT` exported in the shell or placed in the `.env`.

## Settings

| Variable | Default | Meaning |
|---|---|---|
| `BASE_URL` | `http://localhost:5210` | App to test (the API is `<BASE_URL>/api/v1`). |
| `MODE` | `logic` | `limits` or `logic` (see above). |
| `SEED_ADMIN_EMAIL` / `SEED_ADMIN_PASSWORD` | `admin@example.com` / none | The seeded admin. The first run rotates it through the forced flow with generated values. |
| `STATE_FILE` | `<tmp>/loadtest-state.json` | Where the rotated admin credentials are kept between runs (never printed). |
| `PSQL_CMD` | empty | Command that runs SQL on stdin against the app database. Only used to plant an invite with a known token; without it that scenario is skipped. |
| `SCALE` | `1` | Multiplies the request counts of the logic mode (minimum 5 per scenario). |
| `RESULTS_FILE` | none | Write the numbers and checks as JSON. |

Exit code: 0 all checks passed, 1 a check failed, 2 the test could not run. The load runs from the host through
Docker's port proxy; the app sees one client address, which is why the per-IP limits matter so much here.

## Reading the result

A 429 is the expected answer to a flood, not a failure. A failure is a 5xx or a network error, a second success for
a one-time credential, or a lockout counter that is off by one. Fixed-window limiters can let one extra window of
requests through when a run straddles a boundary; the checks allow for that where it matters.
