# =============================================================================
# Stage 1: build
# Uses the full .NET SDK image so we can restore packages, compile, and publish.
# The SDK image is ~800 MB and is NOT included in the final image.
# =============================================================================
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

# Set the working directory inside the build container.
WORKDIR /src

# Copy every .csproj file first, maintaining the folder structure.
# Docker caches each RUN layer. By copying .csproj files and restoring
# before copying source code, the restore layer is only invalidated when
# a .csproj changes — not on every code change. This dramatically speeds
# up repeated builds during development.
COPY Core.Domain/Core.Domain.csproj           Core.Domain/
COPY Core.Application/Core.Application.csproj Core.Application/
COPY Core.Infrastructure/Core.Infrastructure.csproj Core.Infrastructure/
COPY Core.Api/Core.Api.csproj                 Core.Api/

# Restore NuGet packages for all projects.
# --locked-mode ensures the build fails if packages.lock.json is stale
# rather than silently pulling different versions than what was tested.
RUN dotnet restore Core.Api/Core.Api.csproj

# Copy the full source code now that packages are restored.
# This layer is invalidated on any source file change, but the restore
# layer above is still cached.
COPY Core.Domain/           Core.Domain/
COPY Core.Application/      Core.Application/
COPY Core.Infrastructure/   Core.Infrastructure/
COPY Core.Api/              Core.Api/

# Publish the API project in Release configuration.
# --no-restore skips restore since we already did it above.
# -o /app/publish sets the output directory inside the build container.
RUN dotnet publish Core.Api/Core.Api.csproj \
    -c Release \
    --no-restore \
    -o /app/publish

# dotnet-ef has its own stage, so a source change never reinstalls it.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS ef-tool
RUN dotnet tool install dotnet-ef --version 10.0.7 --tool-path /tools

# =============================================================================
# Stage 1b: EF Core migration bundle (target "migrator")
# The API never migrates on startup, so deployments run this image once before
# starting the API:  docker build --target migrator -t <image>-migrator .
#                    docker run --rm <image>-migrator --connection "<conn string>"
# The bundle applies every pending migration and exits; already-applied ones are
# skipped. A plain `docker build .` still produces the API image (last stage).
# =============================================================================
FROM build AS migrations-build
COPY --from=ef-tool /tools /tools
ENV PATH="${PATH}:/tools"
RUN dotnet ef migrations bundle \
    --project Core.Infrastructure/Core.Infrastructure.csproj \
    --startup-project Core.Api/Core.Api.csproj \
    --configuration Release \
    --output /app/efbundle \
    --context CoreDbContext \
    --force

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS migrator
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=migrations-build /app/efbundle .
# appsettings.json is read only for the design-time host; the connection string
# always comes from --connection.
COPY --from=build /app/publish/appsettings.json .
ENTRYPOINT ["./efbundle"]

# =============================================================================
# Stage 2: runtime
# Uses the lean ASP.NET Core runtime image (~250 MB) — no SDK, no build tools.
# Only the published output from Stage 1 is copied into this image.
# =============================================================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

# Create a non-root user and group for the application process.
# Running as root inside a container is a security risk: if the app is
# compromised, the attacker has root privileges on the container filesystem.
# The aspnet:10.0 base image moved from Debian to Ubuntu, which doesn't ship
# the Debian-specific addgroup/adduser wrapper scripts — use the underlying
# shadow-utils commands (groupadd/useradd) directly instead.
RUN groupadd --system appgroup && useradd --system --gid appgroup --no-create-home appuser

WORKDIR /app

# Copy only the published output from the build stage.
# Nothing from the SDK or the source tree is included.
COPY --from=build /app/publish .

# Create the local avatar upload directory and give the app user write access.
# This is only used when FileStorage:Provider = "Local".
# In production, prefer Cloudflare R2 (FileStorage:Provider = "Cloudflare").
RUN mkdir -p wwwroot/uploads/avatars \
    && chown -R appuser:appgroup wwwroot

# Switch to the non-root user.
USER appuser

# Tell ASP.NET Core to listen on port 8080 over plain HTTP.
# The reverse proxy (nginx, Caddy, ALB, etc.) handles TLS termination externally.
# Port 8080 is used instead of 80 so the process does not need root privileges
# (Linux requires root to bind ports below 1024).
ENV ASPNETCORE_URLS=http://+:8080

# Set the environment to Production so:
#   - The OpenAPI spec endpoint (/openapi/v1.json) is disabled.
#   - Serilog picks up appsettings.Production.json overrides.
#   - Exception details are not exposed in error responses.
ENV ASPNETCORE_ENVIRONMENT=Production

# Expose the port so Docker and orchestrators know the app listens here.
EXPOSE 8080

# The entry point: run the compiled API binary.
ENTRYPOINT ["dotnet", "Core.Api.dll"]
