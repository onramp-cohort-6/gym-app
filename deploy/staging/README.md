# Staging deployment (Plan.md Phase 9)

What's here:

| File | Purpose |
|---|---|
| `docker-compose.staging.yml` | PostgreSQL → one-shot migrations → API → Caddy (automatic TLS). Only Caddy publishes ports. |
| `Caddyfile` | TLS + reverse proxy for `STAGING_API_DOMAIN` (API and the SignalR hub). |
| `.env.example` | Every value the server needs. Copy to `.env` on the server; never commit it. |
| `../../.github/workflows/deploy-staging.yml` | On push to `stage`: build + push images to GHCR, copy this folder's compose file and Caddyfile to the server, pull and restart. **Off until `STAGING_DEPLOY_ENABLED=true`.** |

The stack was smoke-tested locally (`STAGING_API_DOMAIN=localhost`): migrations applied,
`https://localhost/health` and `/health/ready` 200, login with the seeded admin, refresh cookie
`Secure; HttpOnly; SameSite=Strict; Path=/api/v1/auth`, the dev default admin refused, OpenAPI and
Swagger off by default (`SWAGGER_ENABLED=true` to serve it), API and DB ports not published, real client IP recorded through Caddy.

## One-time server setup (owner)

1. **Server**: a Hostinger VPS (Ubuntu) with Docker Engine and the compose plugin installed.
   Create a deploy user in the `docker` group and add an SSH public key to its
   `~/.ssh/authorized_keys`. Open ports 80 and 443 (and 22 for SSH) in the firewall.
2. **DNS**: an `A` record for the API hostname (e.g. `staging-api.example.com`) → the server's IP.
   Caddy requests the Let's Encrypt certificate on first start; DNS must resolve first.
3. **Folder + .env** on the server:
   ```bash
   mkdir -p ~/starter-staging && cd ~/starter-staging
   # copy .env.example here as .env (scp, or paste), then fill in every value:
   #   STAGING_API_DOMAIN, POSTGRES_PASSWORD, JWT_KEY (openssl rand -base64 48),
   #   CORS_ORIGIN_0 (staging frontend URL), SEED_ADMIN_EMAIL, SEED_ADMIN_PASSWORD
   chmod 600 .env
   ```
4. **GitHub** (backend repo → Settings → Secrets and variables → Actions):
   - secrets `STAGING_HOST`, `STAGING_USER`, `STAGING_SSH_KEY` (private key of the deploy user),
     `STAGING_SSH_FINGERPRINT` (the server's host key fingerprint, from
     `ssh-keyscan <host> | ssh-keygen -lf -` — check it against the server console),
     `STAGING_GHCR_TOKEN` (a token with `read:packages`; skip if you make the two GHCR packages
     public);
   - optional variable `STAGING_DIR` (default `~/starter-staging`);
   - create the `staging` environment (Settings → Environments) — add required reviewers there
     if you want a manual approval before each deploy;
   - finally the variable `STAGING_DEPLOY_ENABLED` = `true`.
5. **First deploy**: run the workflow (Actions → Deploy staging → Run workflow) or push to `stage`.
   Then check from outside: `curl https://<STAGING_API_DOMAIN>/health` → 200.
6. **First login**: sign in with `SEED_ADMIN_EMAIL` / `SEED_ADMIN_PASSWORD`, change the password,
   then you may clear `SEED_ADMIN_PASSWORD` from `.env` (seeding only runs while no platform admin
   exists).

## Manual deploy without GitHub Actions

```bash
# on the server, in ~/starter-staging, with docker-compose.staging.yml + Caddyfile + .env present
echo "$GHCR_TOKEN" | docker login ghcr.io -u <github-user> --password-stdin   # if packages are private
docker compose -f docker-compose.staging.yml pull
docker compose -f docker-compose.staging.yml up -d
docker compose -f docker-compose.staging.yml logs -f api
```

## Operations

- **Migrations** run automatically before the API on every `up` (service `migrate`); if one
  fails, `up` stops before (re)starting the API — see `docker compose logs migrate`. (Not yet
  exercised on a real server: check what is running with `docker compose ps` after a failure.)
- **Backups**: `docker compose -f docker-compose.staging.yml exec -T db pg_dump -U starter starter > backup.sql`.
- **Uploads** (when `FILE_STORAGE_PROVIDER=Local`) live in the `uploads` volume.
- **Rate limit**: `AUTH_RATE_LIMIT_PER_MINUTE` sets the shared login/refresh/switch bucket
  (one global bucket, not per IP — a per-user/per-IP limiter is Plan.md Phase 21 work).
- **Frontend**: the refresh cookie is `SameSite=Strict`, so the staging frontend must be served
  from the same site as the API (e.g. `staging.example.com` + `staging-api.example.com`). See
  `docs/frontend-integration.md`.
