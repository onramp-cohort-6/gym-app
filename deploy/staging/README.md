# Stage (and demo) deployment

One server, one shared Caddy, one stack per environment. Each stack is PostgreSQL, Redis, a one-shot
migrator and the API. The API image already contains the web client, so **the web app and the API have
the same URL** (`/` is the app, `/api/v1` the API).

| File | Purpose |
|---|---|
| `CHECKLIST.md` | Start here: secrets, server setup, first deploy, failures. |
| `docker-compose.staging.yml` | One stack. No public ports; the API joins the `gym-proxy` network. |
| `deploy.sh` | On the server: pull, back up, migrate, start, smoke test, restore on failure. |
| `smoke.sh` | Health, public settings, sign-in, own permissions, sign-out. Runs by hand too. |
| `.env.example` | Every value a stack needs. Copy to `.env` on the server; never commit it. |
| `../edge/` | The Caddy that owns ports 80 and 443 and routes each host name to its stack. |

Images come from CI: `ghcr.io/onramp-cohort-6/gym-app` and `gym-app-migrator`, tagged
`tree-<git tree hash>`, published on a push to `stage` after the tests pass. The deploy job then uses
exactly those images, one deploy at a time, and a running deploy is never cancelled. It does nothing
unless the repository variable `STAGING_DEPLOY_ENABLED` is `true`.

`docker compose` needs both `--env-file .env` and `--env-file release.env` here; `release.env` names the
running images and is written by `deploy.sh`.

## Deploying by hand

```bash
# in ~/gym-stage, with incoming/ holding docker-compose.staging.yml, deploy.sh and smoke.sh
IMAGE_API=ghcr.io/onramp-cohort-6/gym-app:tree-<hash> \
IMAGE_MIGRATOR=ghcr.io/onramp-cohort-6/gym-app-migrator:tree-<hash> \
  bash incoming/deploy.sh
```

The packages are private: log in first (`docker login ghcr.io`) with a `read:packages` token, or pass
`GHCR_USER` and `GHCR_TOKEN`.
