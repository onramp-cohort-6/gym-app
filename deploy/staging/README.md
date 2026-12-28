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

## Android app download

`deploy/publish-apk.sh` builds the release APK against this stack and publishes it with a landing page to
the public R2 bucket `gymhive-downloads` (never a media bucket):
`https://downloads.yasserbr.dev/index.html` and `/gymhive.apk`.

Needs `fvm`, the Android SDK, a JDK 21 or newer (`APK_JAVA_HOME` if it is not under `~/development`),
Node, and `npx wrangler login` once. The APK is signed with the computer's Android debug key, so publish
from one computer and keep a copy of `~/.android/debug.keystore`.

The page's contact buttons need `CONTACT_WHATSAPP` (for example `+961 00 000 000`) and `CONTACT_EMAIL`, set in
the environment or in `~/secrets/gymhive/contact.env`. Neither belongs in Git.
