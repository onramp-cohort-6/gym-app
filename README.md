# mono-reactnet-starter

One repository, one app: a .NET 11 API (Clean Architecture) and a React admin client.

| Part | Folder | Notes |
|---|---|---|
| API | `Core.Api`, `Core.Application`, `Core.Domain`, `Core.Infrastructure`, `Core.Test` | ASP.NET Core, EF Core, PostgreSQL |
| Client | `Core.Client` | React, Vite, TypeScript |

Runtime: React at `/`, the API at `/api/v1`. In development one `dotnet run` starts both (below). In
production one published app serves both: see "Publish and run as one app".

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

## Publish and run as one app

```bash
dotnet publish Core.Api -c Release -o out
```

Publishing builds `Core.Client` with `VITE_API_BASE_URL=/api/v1` (running `npm ci` first if `node_modules` is
missing) and copies the result into `out/wwwroot`. Run it with `dotnet out/Core.Api.dll` (set
`ConnectionStrings__CoreDb`, `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`, `Seed__AdminEmail` and
`Seed__AdminPassword`, as for any non-Development run).

| URL | Served by |
|---|---|
| `/`, `/users/42`, any client route | `index.html` (GET and HEAD only), `Cache-Control: no-cache` |
| `/assets/<name>-<hash>.js`, `.css` | the build output, `public, max-age=31536000, immutable` |
| `/api/...`, `/health`, `/openapi`, `/swagger` | the API; unknown paths are 404, never `index.html` |
| `/uploads/avatars/<name>.webp` | the `Local` storage provider's own folder (`FileStorage:Local:BasePath`), `.webp` only, no listing; the rest of `wwwroot/uploads` is hidden from the client static files |

- Client responses carry the headers of `Core.Client/nginx/security-headers.inc`. API responses keep
  `Content-Security-Policy: default-src 'none'`. A test keeps the two in step.
- SignalR (`/api/v1/hubs/notifications`) and the `SameSite=Strict` refresh cookie work because the client and the
  API share one origin.
- `-p:SkipClientBuild=true` publishes an already built `Core.Client/build` (used by the Docker SDK stage);
  `-p:SkipClientPublish=true` publishes the API alone. Without a client build the publish fails with a clear message.
- Without `wwwroot/index.html` (development) the API runs alone and nothing above applies.

## Docker

One root `Dockerfile` builds the whole app. Stages: `client-build` (Node: `npm ci` with a cache mount, then the
Vite build with `/api/v1`), `build` (.NET SDK: `.csproj` files, then restore, then publish with
`SkipClientBuild`, so npm never runs there), `ef-tool` (`dotnet-ef` on its own), `migrator` (EF migration
bundle) and `runtime` (non-root, no SDK and no Node). A plain `docker build .` produces `runtime`.

```bash
cp .env.example .env                      # fill in POSTGRES_PASSWORD, JWT_KEY, SEED_ADMIN_PASSWORD (.env is git-ignored)
docker compose up --build                 # db, then the migrator (applies the migrations and exits), then the app
```

- App: http://localhost:5210 (`APP_PORT` changes it). The database is on `127.0.0.1:5451`, apart from the
  development database on 5450.
- Sign in with `SEED_ADMIN_EMAIL` and `SEED_ADMIN_PASSWORD`. You are asked to set a new email and password.
- Browsers send the `Secure` refresh cookie over plain `http://localhost` (Chrome, Firefox); anywhere else, put
  HTTPS in front of the app.
- `docker compose down -v` also wipes the database volume.
- **Changing `.dockerignore`:** Tailwind v4 scans the client folders for class names, so what reaches the build
  decides the CSS. `Core.Client/docs/` and `Core.Client/.claude/` must stay in the context: excluding them
  changed `index-BA6kUbBu.css` into `index-CHdf7aYE.css`. After any change, build the client from a clean
  checkout and from the image and compare the hash-named files (they must match).
- CI (`ci-docker.yml`) builds both targets with the GitHub Actions layer cache (`type=gha`) and validates the
  compose file.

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
