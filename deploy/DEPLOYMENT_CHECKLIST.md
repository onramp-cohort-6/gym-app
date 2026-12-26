# Per-instance deployment checklist and environment reference

Each instance is a separate stack (own database, Redis, secrets). Repeat this for every instance. For the stage and
demo server, start with `deploy/staging/CHECKLIST.md`.
The values below go in the stack's `.env` (next to `deploy/staging/docker-compose.staging.yml`). The API image serves
the web client itself, so one URL covers both.

## A. Environment variables (stack `.env`)

| # | Variable | Required | Purpose | Example / default |
|---|---|---|---|---|
| 1 | `STACK_NAME` | yes | Names the compose project (`gym-<name>`) and the API's address on the proxy network (`<name>-api`) | `stage` or `demo` |
| 2 | `POSTGRES_USER` | no | Database user | `starter` (default) |
| 3 | `POSTGRES_DB` | no | Database name | `starter` (default) |
| 4 | `POSTGRES_PASSWORD` | yes | Database password; long random, no spaces | `openssl rand -base64 24` |
| 5 | `JWT_KEY` | yes | JWT signing key, at least 32 bytes; unique per instance; changing it signs everyone out | `openssl rand -base64 48` |
| 6 | `PUBLIC_URL` | yes | The stack's address: https, no trailing slash. Web app and API share it; also used for links in emails | `https://stage.example.com` |
| 7 | `CORS_EXTRA_ORIGIN` | no | Second allowed origin | `http://localhost:5173` (default) |
| 9 | `SEED_ADMIN_EMAIL` | first start | First platform admin, created only if none exists. Empty = no seeding | `admin@client1.example.com` |
| 10 | `SEED_ADMIN_PASSWORD` | first start | Its password, at least 12 characters, upper+lower+digit+special. Change after first login | long random |
| 11 | `FILE_STORAGE_PROVIDER` | no | `Local` (uploads volume) or `Cloudflare` (R2; credentials are set on the Integrations settings page) | `Local` (default) |
| 12 | `EMAIL_PROVIDER` | no | `Logging` (sends nothing) or `Resend` | `Logging` (default) |
| 13 | `SMS_PROVIDER` | no | `Logging` or `Twilio` | `Logging` (default) |
| 14 | `WHATSAPP_PROVIDER` | no | `Logging` or `Twilio` | `Logging` (default) |
| 15 | `PUSH_PROVIDER` | no | `Logging` or `Firebase` | `Logging` (default) |
| 16 | `AUTH_RATE_LIMIT_PER_MINUTE` | no | Requests per minute per client IP for login/refresh/register/reset/verify-email | `30` (default) |
| 17 | `SWAGGER_ENABLED` | no | Serve Swagger/OpenAPI. Keep `false` on anything internet-facing | `false` (default) |
| 17a | `STUBS_ENABLED` | no | Contract stub routes (S0.1) answer 200 with fixed sample data instead of 501. Staging only, when client teams build against it; never production | `false` (default) |
| 18 | `REDIS_PASSWORD` | yes | Password of the bundled Redis cache. No commas or spaces (it is embedded in a connection string) | `openssl rand -hex 24` |
| 19 | `REDIS_KEY_PREFIX` | no | Key prefix. Must be unique per instance if several instances ever share one Redis | `client1` (default `starter`) |
| 20 | `REDIS_TTL_SECONDS` | no | Safety-net expiry of cached entries (explicit invalidation is the main mechanism) | `120` (default) |
| 21 | `DATAPROTECTION_CERT_FILE` | strongly recommended | File NAME of a PKCS#12 (.pfx) inside `./secrets/`; encrypts the key ring that protects TOTP seeds and integration secrets. Empty = keys stored unencrypted in the DB | `dataprotection.pfx` |
| 22 | `DATAPROTECTION_CERT_PASSWORD` | with 21 | Password of that .pfx | long random |
| 23 | `RETENTION_ACTIVITY_LOG_DAYS` | no | Delete audit log rows older than this; `0` keeps forever | `365` (default) |
| 24 | `RETENTION_NOTIFICATION_DAYS` | no | Delete notifications (and per-user rows) older than this; `0` keeps forever | `180` (default) |
| 25 | `RETENTION_BATCH_SIZE` | no | Rows per delete statement | `5000` (default) |
| 26 | `IMAGE_API`, `IMAGE_MIGRATOR` | yes, in `release.env` | The images to run, written by `deploy.sh`, not by hand | `ghcr.io/onramp-cohort-6/gym-app:tree-<hash>` |

Also accepted by the API as extra `api.environment` entries (`Section__Key`), not in the compose file by default:
`Jwt__ExpiresInMinutes` (15), `PasswordPolicy__MinLength` (12), `RateLimiting__Auth__WindowSeconds` (60),
`Redis__CommandTimeoutMs` (250), `Redis__FailureBackoffSeconds` (5), `ImageProcessing__*`, `FileStorage__Local__*`.

### Web client (built into the image)
The image is built with `VITE_API_BASE_URL=/api/v1` (same origin). Firebase web push needs the
`VITE_FIREBASE_*` values at build time; CI does not pass them yet, so web push stays off.

## B. Non-`.env` server steps (once per instance)

1. **Data Protection certificate** (skip only if you accept unencrypted keys):
   ```bash
   mkdir -p secrets && cd secrets
   openssl req -x509 -newkey rsa:3072 -nodes -keyout dp.key -out dp.crt -days 3650 -subj "/CN=starter-dataprotection"
   openssl pkcs12 -export -out dataprotection.pfx -inkey dp.key -in dp.crt -password pass:CHANGE_ME
   shred -u dp.key dp.crt
   chmod 644 dataprotection.pfx      # the container's non-root user must be able to read it; it is password protected
   chmod 755 . && cd ..
   ```
   The compose file mounts `./secrets` read-only at `/run/secrets`. Put the file name in `DATAPROTECTION_CERT_FILE`.
   **Back the .pfx and its password up (per instance).** Losing it makes the stored TOTP seeds and integration secrets
   unreadable. Keys already in the database stay readable; new keys are encrypted from the first start with the cert.
2. **Database extension**: the migration runs `CREATE EXTENSION IF NOT EXISTS citext`. The bundled `pgvector/pgvector:0.8.7-pg17-trixie`
   user is a superuser, so nothing to do. On a managed/external PostgreSQL run once as an owner/superuser:
   `CREATE EXTENSION IF NOT EXISTS citext;` and check with `\dx`.
3. **Redis** is bundled in the compose file (no persistence, 128 MB, LRU, not published). With an external Redis set
   `Redis__ConnectionString` on the `api` service yourself and remove the `redis` service/`depends_on`.
4. **Firewall**: only 80/443 (and SSH). Do not publish 5432, 6379 or 8080.
5. **Back up** the PostgreSQL volume before the first deploy of this version (migrations add columns/indexes, convert
   `Users.Email` to `citext` and delete orphaned tickets).

## C. Rollout order

1. Set up the edge and the stack as in `deploy/staging/CHECKLIST.md`, and create `./secrets` (step B1).
2. Compare `deploy/staging/.env.example` with the server's `.env` and add every new variable. Compose refuses to
   start if a required one is missing.
3. Deploy with `deploy.sh` (CI runs it on a push to `stage`): pull, back up, migrate, start, smoke test.
4. Then by hand: sign in; change a role's permissions and confirm the effect on the next request; toggle a feature
   switch and confirm; try an 11-character password (rejected) and a 12-character one (accepted).

## D. Behaviour changes to expect after the pull
- Passwords: minimum 12 characters for new/changed passwords. Existing passwords keep working and are upgraded to the
  stronger hash on the next successful login.
- Ten wrong passwords (or MFA codes) lock password login for 15 minutes.
- Existing installs see the first-run setup wizard once (`SetupCompleted` defaults to false).
- Old rows are purged daily: expired tokens/codes, audit log older than 365 days, notifications older than 180 days
  (change or disable with the `RETENTION_*` values).
- If Redis is down the API keeps working (reads PostgreSQL) and logs a warning.
