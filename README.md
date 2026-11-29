# mono-reactnet-starter

One repository, one app: a .NET 11 API (Clean Architecture) and a React admin client.

| Part | Folder | Notes |
|---|---|---|
| API | `Core.Api`, `Core.Application`, `Core.Domain`, `Core.Infrastructure`, `Core.Test` | ASP.NET Core, EF Core, PostgreSQL |
| Client | `Core.Client` | React, Vite, TypeScript |

Target runtime: React at `/`, the API at `/api/v1`. In development one `dotnet run` starts both
(below). The single published app, where .NET serves the built React, comes in a later stage (see `CLAUDE.md`).

## Run locally (development)

Requirements: .NET 11 SDK, `dotnet-ef` 11, Node 20.19+ (or 22), Docker.

```bash
./run-starter.sh          # Linux/macOS: Postgres in Docker, migrations, then the one dotnet run below
run-starter.bat           # Windows equivalent
```

Or by hand, once the database is up and migrated:

```bash
dotnet run --project Core.Api --launch-profile https
```

This starts the API and the Vite dev server (hot reload) together. The first run installs the npm packages
when `Core.Client/node_modules` is missing. Opening https://localhost:7125 redirects the browser to Vite.
Ctrl+C stops both. The `http` launch profile runs the API alone. `dotnet test`, `dotnet ef` and
`dotnet publish` never start npm.

- App: http://localhost:5273 (Vite proxies `/api` and `/uploads` to the API)
- API and Swagger: https://localhost:7125/swagger
- Database: Docker container `mono-reactnet-postgres`, port 5450, database `mono-reactnet-db`
- First sign-in: `admin@example.com` / `Admin@1234`. You are asked to set a new email and password.

## Verify

```bash
dotnet build BackendStarter.slnx
dotnet test BackendStarter.slnx           # needs Docker
cd Core.Client && npm ci && npm run lint && npm run build
```

## More

- `CLAUDE.md`: project rules and where the guides are.
- `docs/backend/README.md`, `docs/backend/CLAUDE.md`: the backend starter guides.
- `Core.Client/README.md`, `Core.Client/CLAUDE.md`: the client starter guides.
- `STARTERS.md`: where the code came from and how to take starter updates.
