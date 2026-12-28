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
| `../deploy-latest.sh` | On your PC: deploy a release to the server, then publish its Android app. |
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

## Backups

`deploy.sh` dumps the database to `<stack>/backups/` before every deploy. It keeps the backup taken before the
last successful deploy of a new version, however many runs fail after it, and 5 others.

## One command from a PC

`deploy/deploy-latest.sh [tag] [--dry-run]` deploys a `vX.Y.Z` or `vX.Y.Z-rc.N` tag (default: the highest). It
copies that tag's stack files to `<stack>/incoming-manual/` and runs its `deploy.sh`, which shares its lock with
the CI deploy. Only when that succeeds, it builds the signed APK from the tag (or reuses the one already uploaded)
and uploads `gymhive-<tag>.apk` and `gymhive.apk` to the `gymhive-downloads` bucket. It refuses an unknown tag, a
working tree with uncommitted files and missing images, and on a failure prints how to roll back. Run it from a
clean clone or worktree.

It needs Docker, `curl` 8, `fvm`, the Android SDK, a JDK 21, and these files in `~/secrets/gymhive/`
(`chmod 700` the folder, `chmod 600` the files; `KEY=value` lines):

| File | Keys |
|---|---|
| `deploy.env` | `SERVER` (SSH name). Optional: `STACK_DIR`, `API_BASE_URL`, `DOWNLOADS_URL`, `IMAGES`, `NEIGHBOUR_HEALTH_URLS` (space separated; the gym is stopped if one fails after the deploy) |
| `r2.env` | `R2_ACCOUNT_ID`, `R2_ACCESS_KEY_ID`, `R2_SECRET_ACCESS_KEY`: an R2 token with object read and write on `gymhive-downloads` only |
| `key.properties` | `storeFile`, `storePassword`, `keyAlias`, `keyPassword` of the release key (the keystore beside it) |
| `smoke.env` | `SMOKE_EMAIL`, `SMOKE_PASSWORD`; left out, you are asked |
| `ghcr.env` | Only if the server is not logged in to GHCR: `GHCR_USER`, `GHCR_TOKEN` (`read:packages`) |

Keep a copy of the keystore somewhere safe: without it, installed apps cannot be updated.

## Android app download

`deploy/publish-apk.sh` builds the release APK against this stack and publishes it with a landing page to
the public R2 bucket `gymhive-downloads` (never a media bucket):
`https://downloads.yasserbr.dev/index.html` and `/gymhive.apk`.

Needs `fvm`, the Android SDK, a JDK 21 or newer (`APK_JAVA_HOME` if it is not under `~/development`),
Node, and `npx wrangler login` once. The APK is signed with the release key that
`~/secrets/gymhive/key.properties` names; without that file the script stops. For a tagged release use
`deploy-latest.sh`, which also sets the version: an APK published from here keeps the version in `pubspec.yaml`,
and phones refuse it over a newer one.

The page's contact buttons need `CONTACT_WHATSAPP` (for example `+961 00 000 000`) and `CONTACT_EMAIL`, set in
the environment or in `~/secrets/gymhive/contact.env`. Neither belongs in Git.
