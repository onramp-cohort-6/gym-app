# mono-reactnet-starter

One repository, one app: a .NET 11 API (Clean Architecture) and a React admin client.

| Part | Folder | Notes |
|---|---|---|
| API | `Core.Api`, `Core.Application`, `Core.Domain`, `Core.Infrastructure`, `Core.Test` | ASP.NET Core, EF Core, PostgreSQL |
| Client | `Core.Client` | React, Vite, TypeScript |

Target runtime: React at `/`, the API at `/api/v1`. Today the two still start separately; the single
`dotnet run` and the single published app are built in the next stages (see `CLAUDE.md`).

## Run locally (development)

Requirements: .NET 11 SDK, `dotnet-ef` 11, Node 20.19+ (or 22), Docker.

```bash
./run-starter.sh          # Linux/macOS: Postgres in Docker, migrations, API, client
run-starter.bat           # Windows equivalent
```

- App: http://localhost:5173 (Vite proxies `/api` to the API)
- API and Swagger: https://localhost:7025/swagger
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
