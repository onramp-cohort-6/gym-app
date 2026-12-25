# Stage deploy checklist

A push to `stage` runs the tests, publishes the images, then deploys them (job `Deploy stage` in
`.github/workflows/ci.yml`). Nothing is deployed from `development`.

## What, where, who rotates it

| What | Where it lives | Who rotates it, and when |
|---|---|---|
| `STAGING_DEPLOY_ENABLED` (`true` to deploy) | GitHub **repository variable** | Server owner. Remove to pause deploys |
| `STAGING_DIR` (optional, default `gym-stage`, no `~`) | GitHub repository variable | Server owner |
| `STAGING_HOST`, `STAGING_USER` | GitHub secrets, environment `staging` (see note) | Server owner, when the server changes |
| `STAGING_SSH_KEY`, `STAGING_SSH_FINGERPRINT` | GitHub secrets, environment `staging` | Server owner: key yearly or when someone leaves; fingerprint on a new server |
| `STAGING_SMOKE_EMAIL`, `STAGING_SMOKE_PASSWORD` | GitHub secrets, environment `staging` | Server owner, when the test account changes |
| Registry token | Nothing to store: each run uses its own short-lived token | GitHub |
| `POSTGRES_PASSWORD`, `REDIS_PASSWORD`, `JWT_KEY` | `.env` on the server only, generated there, `chmod 600` | Server owner. A new `JWT_KEY` signs everyone out. A new database password also needs `ALTER USER` in PostgreSQL |
| `SEED_ADMIN_EMAIL`, `SEED_ADMIN_PASSWORD` | `.env` on the server | Used once; clear the password after the first login |
| Data Protection `.pfx` and its password | `secrets/` and `.env` on the server, plus an offline copy | Server owner. Losing it makes stored TOTP seeds and integration secrets unreadable |
| Firebase and R2 credentials | The app's Integrations page (stored encrypted in the database) | Gym platform admin |
| `release.env`, `backups/` | The stack folder on the server, written by `deploy.sh` | Nobody by hand |

Note: creating a GitHub environment and its secrets needs a repository **admin**. Without one, create
the same names as **repository** secrets; the workflow reads them the same way.

Rules for stage: `STUBS_ENABLED=true` only while stubs are the only implementation of what a client team
needs, then `false`. `SWAGGER_ENABLED=false`. Email, SMS and WhatsApp stay `Logging`.

## Server setup, once

1. Ubuntu with Docker Engine and the compose plugin; a deploy user in the `docker` group with the public
   SSH key; firewall open for 22, 80 and 443 only. DNS `A` records for the stage (and demo) host.
2. Edge: copy `deploy/edge/` to `~/gym-edge`, copy `.env.example` to `.env`, set the host names, then:
   ```bash
   docker network create gym-proxy
   docker compose -f docker-compose.edge.yml up -d
   ```
3. Stack: `mkdir -p ~/gym-stage/secrets`, copy `.env.example` to `~/gym-stage/.env`, fill it in
   (`openssl rand -hex 24` for passwords, `openssl rand -base64 48` for `JWT_KEY`), `chmod 600 .env`.
   Create the certificate in `secrets/` (`deploy/DEPLOYMENT_CHECKLIST.md`, section B).
4. GitHub: add the secrets, then `STAGING_DEPLOY_ENABLED=true` **before** the merge into `stage`.

The demo stack is the same compose file in another folder with its own `.env` (`STACK_NAME=demo`) and its
own secrets. It shares one thing with stage: the `gym-proxy` network and the Caddy on it.

## First deploy

The first run is expected to fail at the sign-in check, because the test account does not exist yet. The
API is left running. Open the web app, sign up a normal account (no MFA; do not use the seeded admin,
which must change its password first), save its email and password as the two smoke secrets, then
re-run the failed job.

## When a deploy fails

- Migration failed: the previous version still runs. Migrations that already applied stay applied.
- Start or smoke test failed: the previous version is restored. The database is **not** rolled back.
- To restore the database, use the dump in `backups/` (the `db-ops` skill). The last 5 are kept; copy
  them off the server too, and remove old images now and then (`docker image prune -a`).

By hand, in the stack folder:

```bash
docker compose -f docker-compose.staging.yml --env-file .env --env-file release.env ps
SMOKE_EMAIL=<test account> bash smoke.sh
```
