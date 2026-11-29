# Starters

This repository was created from two starters. They stay the **source of truth** and are not linked to
this repository in git (no subtree, no submodule, no remote). Updates are ported by hand.

| Part | Source repository | Branch | Imported commit | Lives in |
|---|---|---|---|---|
| Backend | https://github.com/yasserbraidy/dotnet-backend-starter | `stage` | `ff95b21` | repository root (`Core.*`) |
| Client | https://github.com/yasserbraidy/react-admin-starter | `stage` | `fe5433d` | `Core.Client/` |

## Deliberate differences from the imports

- The backend `README.md` and `CLAUDE.md` moved to `docs/backend/`.
- `.claude/settings.local.json` was **not** imported: the starter tracks a personal local permissions file by mistake.
- Project settings changed on top of the import (database, container, volume, port, JWT, run scripts,
  workflows). Each is its own commit; skip them when porting back to a starter.
- Target framework and packages moved to .NET 11 (own commit).

## Starter files changed in this repository

Generic (worth sending back to the starters):
- `Core.Api/Middleware/SecurityHeadersMiddleware.cs`: client policy when the client is served.
- `Core.Api/Program.cs`, new `Core.Api/Spa/`: serve the client from `wwwroot` (uploads hidden, fallback rules).
- `Core.Api/Core.Api.csproj`: SpaProxy (Debug), `PublishClient` target.
- `Core.Api/Properties/launchSettings.json`: https profile starts the client.
- `Core.Client/package.json` (`predev`), `Core.Client/vite.config.ts` (`strictPort`).
- `Core.Test/ClientHostingTests.cs`: tests for the above.
- `Core.Infrastructure.csproj`, `Core.Application.csproj`: redundant package references removed.
- Root `Dockerfile` (client-build stage, `SkipClientBuild`), `.dockerignore`, `docker-compose.yml`: one image serves the client. The client's own `Dockerfile`, `docker-compose.yml` and `.dockerignore` were deleted (the nginx image is no longer used; `Core.Client/nginx/` stays, its `security-headers.inc` is tested against the API).

Project-specific (skip when porting back): ports (API 7125/5121, Vite 5273), database, container, volume, JWT
names and dev key, `docker-compose.yml`, `.env.example`, `run-starter.*`, `.github/workflows/`, root docs.

## Taking a starter update

1. In a clone of the starter, list what changed: `git log --oneline <imported commit>..origin/stage`.
2. Ask Claude to port the relevant changes. Skip the differences listed above.
3. Build and test (`dotnet build`, `dotnet test`, `npm ci`, `npm run lint`, `npm run build`); check EF migrations.
4. Update the "Imported commit" column in the same pull request.

## Sending a fix back

One isolated `fix(starter):` commit without project code, then open a pull request in the starter.
