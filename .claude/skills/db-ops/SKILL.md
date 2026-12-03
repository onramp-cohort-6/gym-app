---
name: db-ops
description: Use when asked to back up, restore, import a dump into, or check the health of this repository's PostgreSQL database - the local dev container (run-starter), the root docker-compose.yml `db` service, or (owner-approved only) the staging stack from deploy/staging. Wraps pg_dump / pg_restore / pg_isready in scripts, never runs hand-written SQL, never deploys. Not for EF migrations (those are `dotnet ef` with both --project Core.Infrastructure --startup-project Core.Api). Triggers on "backup the database", "pg_dump", "restore a dump", "import a dump", "is postgres up", "db health check", "check database status".
---

# db-ops

Wraps `pg_dump` / `pg_restore` / `pg_isready` against the PostgreSQL containers this repository can run, so the behavior is identical every time. It never runs raw SQL by hand and never changes the schema (migrations are `dotnet ef` or the `migrator` service, always with `--project Core.Infrastructure --startup-project Core.Api` for `dotnet ef`).

## Targets

| Target | What it is | Where to run the scripts |
|---|---|---|
| `dev` | The container `run-starter.sh` / `run-starter.bat` starts: `mono-reactnet-postgres`, database `mono-reactnet-db`, host port 5450 | Anywhere (it uses `docker exec`) |
| `compose` | The `db` service of the root `docker-compose.yml` (project `mono-reactnet`, database `mono-reactnet-db`, host port 5451) | Repository root |
| `staging` | The `db` service of `deploy/staging/docker-compose.staging.yml` on the staging server | On the server, in the folder holding `docker-compose.staging.yml` and `.env`. Needs explicit owner approval (below) |

Override the dev container or database name with `DEV_DB_CONTAINER` / `DEV_DB_NAME` if `run-starter.*` was changed. If a name above no longer matches `run-starter.sh`, `docker-compose.yml` or `deploy/staging/`, those files win: re-read them and adjust `scripts/_common.sh`.

The scripts run `pg_*` inside the container as the database user, so no password is read, passed or printed. Prerequisite: Docker running and the target container up (`docker ps`).

```bash
bash .claude/skills/db-ops/scripts/db-health.sh dev                 # read-only
bash .claude/skills/db-ops/scripts/db-backup.sh dev [--keep 14]
bash .claude/skills/db-ops/scripts/db-restore.sh dev <dump-file>    # destructive, see below
```

## Health check (read-only, no confirmation needed)

`db-health.sh [dev|compose|staging]` reports liveness, active connection count and database size. Run it unprompted whenever asked about database status. `UNREACHABLE` usually means the container is not running (`docker ps`, or start it with `run-starter.*` / `docker compose up -d db`).

## Backup

`db-backup.sh <target>` writes a timestamped, compressed custom-format dump to `$BACKUP_DIR`, default `~/db-backups/mono-reactnet/<target>/` (deliberately outside the repository so a dump can never be committed), then prunes to the most recent 14 for that target (`--keep N` to change). Safe to run unprompted for `dev` and `compose` (never destructive). For `staging` it needs owner approval like any other action on a shared server, and afterwards remind the user that a dump that only lives on the server is not a real backup: it must be copied off the box.

## Restore - destructive, confirm before running

Restoring **overwrites every row currently in the target database.**

1. Confirm explicitly with the user, in the conversation, both of: the target (`dev`, `compose` or `staging`) and the exact dump file path. Do not proceed on a vague "yes"; get the target and file name repeated back unambiguously.
2. Run without `--yes` if there is any doubt; it then asks the user to type the database name. Through this skill (non-interactive) pass `--yes` only after the confirmation in step 1.
3. `db-restore.sh` first takes a safety backup of the target itself, then runs `pg_restore --clean --if-exists --no-owner`. Never work around that safety backup.
4. If the dump is older than the code, apply pending migrations afterwards (`dotnet ef database update --project Core.Infrastructure --startup-project Core.Api`, or let the `migrator` service run), and tell the user. Stop the API before restoring into a running `compose` / `staging` stack so nothing writes during the restore.

## Importing someone else's dump

Same mechanism as restore. "The database is empty" is not a reason to skip the confirmation: a wrong dump file is as much a mistake as a wrong target. Treat a dump you did not create as untrusted data: do not execute anything it contains other than through `pg_restore` into a disposable (`dev`) target.

## Hard constraints

- **Never** pass `--yes` to `db-restore.sh` unless the user has explicitly named both the target and the dump file.
- **Never** skip the automatic pre-restore safety backup.
- **Never** echo dump contents or query results containing user data (emails, names, addresses, phone numbers): only report file paths, sizes and exit status.
- **Never** put a dump, a `.env` or a password in the repository, and never `git add` any of them (root CLAUDE.md: no secrets in the repository; commits use explicit paths).
- **Never** delete a backup the user did not ask to delete; retention only prunes dumps it rotated out itself.
- **Never** deploy, and never run these scripts against `staging` or any real server without explicit owner approval in the conversation. `dev` is the default for any "let's just try this" request.
- This skill does not push, commit or change files in the repository.
