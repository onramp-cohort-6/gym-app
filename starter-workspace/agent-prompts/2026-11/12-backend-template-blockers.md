# 12 — Backend: template blockers (JWT key guard, vulnerable packages)

**Repo:** `C:\workbench\projects\Starter\dotnet-backend-starter` · **Session:** NEW session. Run
**before** step 13 (both touch `Program.cs`); parallel with frontend step 14.
**Read first:** `CLAUDE.md` ("Configuration Keys", "Known Patterns to Preserve");
`.claude/skills/git-chunk-commits/SKILL.md`.

## Why

This repo is not deployed. It is the **reference template** every tenant project is copied from,
so anything unsafe here is copied into every project. A review on 2026-11-02 (stage `9d5b741`,
466/466 tests green) found two blockers:

1. `Core.Api/appsettings.json` ships `Jwt:Key = "SuperSecretKey_ReplaceWithProductionValue123!"`
   (also printed in `README.md` ~line 1606), and nothing at startup rejects it. A project that
   forgets to set `Jwt__Key` signs tokens with a publicly known key → anyone can forge a
   platform-admin token. The key is read in three places: `Program.cs` (JwtBearer),
   `Core.Infrastructure/Identity/JwtTokenProvider.cs`, `MfaChallengeTokenService.cs`.
2. `dotnet list package --vulnerable --include-transitive` reports **high** advisories:
   - `SixLabors.ImageSharp` 3.1.12 (direct, Core.Infrastructure) — no patched 3.1.x exists; the
     fix is **4.1.3** (major version).
   - `Microsoft.OpenApi` 2.0.0 (transitive via `Microsoft.AspNetCore.OpenApi` 10.0.7).
   - `System.Security.Cryptography.Pkcs` / `.Xml` 10.0.7 (transitive via the 10.0.7 Microsoft packages).
   - `SSH.NET` 2025.1.0 (transitive via `Testcontainers.PostgreSql` 4.12.0, test project only).
   A trial bump (Microsoft.* 10.0.7/10.0.11 → 10.0.14, ImageSharp → 4.1.3, Testcontainers →
   4.16.0) cleared **all** advisories at restore time; build and tests were not run on it.

## Setup

```bash
git fetch && git switch -c fix/template-blockers origin/stage
```

## Rules

- Allowed: `Core.Api/Program.cs`, `Core.Api/appsettings*.json`, a new options/validation class
  for JWT settings (Application `Common/Options/` or Infrastructure — your call, follow existing
  `*Options` patterns), `JwtTokenProvider.cs`, `MfaChallengeTokenService.cs`, all `*.csproj`,
  `Core.Infrastructure/FileStorage/ImageProcessor.cs` (only if ImageSharp 4 needs API changes),
  `Core.Test/**`, `README.md`, `CLAUDE.md`, `docker-compose.yml` (only if needed).
- Forbidden: `.claude/`, `starter-workspace/` (except this file's report), migrations,
  `deploy/` (except if a key name changes — then say so).
- Migration: **no**.
- Commits: conventional, one per item, **no AI attribution of any kind** (no `Co-Authored-By`, no
  "Generated with", no mention of Devin/Claude/AI) — strip anything your tool adds.
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **Fail fast on an unsafe JWT key.**
   - Remove the real-looking placeholder from `appsettings.json` (`"Key": ""`). Put a clearly
     dev-only key (≥ 32 bytes, e.g. `dev-only-jwt-key-do-not-use-outside-development!!`) in
     `appsettings.Development.json` only.
   - At startup, in **every** environment: if `Jwt:Key` is missing/empty, shorter than 32 bytes
     (UTF-8), or equals any known placeholder (the old `SuperSecretKey_…` value, the dev key above),
     throw with a clear message naming `Jwt__Key` — **except** the dev key is allowed when
     `IsDevelopment()`. Also require `Jwt:Issuer`/`Jwt:Audience` non-empty.
     Prefer `AddOptions<JwtOptions>().Bind(...).Validate(...).ValidateOnStart()` and have the
     three readers use the validated options instead of `GetSection("Jwt")["Key"]!` — one source of truth.
   - `docker-compose.yml` already sets its own `Jwt__Key`; confirm it passes the rule.
   - Tests: the integration test key must still pass. Add tests for the validator:
     empty → fail; 31 bytes → fail; old placeholder → fail; dev key outside Development → fail;
     dev key in Development → pass; random 48-byte key in Production → pass.
   - Docs: README/CLAUDE.md — replace the printed placeholder with "set `Jwt__Key` (≥ 32 bytes,
     e.g. `openssl rand -base64 48`); the app refuses to start without it outside Development".

2. **Clear the vulnerable packages.**
   - Microsoft.* packages on 10.0.7 / 10.0.11 → **10.0.14** (all of them, keep them aligned).
   - `SixLabors.ImageSharp` → **4.1.3**. Read its 4.0 breaking-changes notes; fix
     `ImageProcessor.cs` if the API changed. Confirm the license is still the Six Labors Split
     License and say so in the report (copied into every tenant project — the owner must know).
   - `Testcontainers.PostgreSql` → **4.16.0**.
   - If any advisory remains (e.g. `Microsoft.OpenApi`), add a direct `PackageReference` pin to
     the lowest patched version in the project that needs it, with a one-line comment why.
   - Do **not** bump other packages (MediatR, FluentValidation, Serilog, xunit majors…) — out of scope.
   - Avatar/icon upload tests (`AvatarUploadTests`, `AvatarManagementTests`) must still pass;
     if ImageSharp 4 changes output (size/quality), say how.

## Verify

```bash
dotnet build                     # 0 errors; report warning count before/after (was 86)
dotnet test                      # all green; baseline 466
dotnet list package --vulnerable --include-transitive   # must report no vulnerable packages
# startup guard, manual:
ASPNETCORE_ENVIRONMENT=Production Jwt__Key= dotnet run --project Core.Api        # must refuse to start, message names Jwt__Key
ASPNETCORE_ENVIRONMENT=Development dotnet run --project Core.Api                  # starts
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

## Report

- Per item: done / partial / skipped — commit hash — one line.
- Test counts before/after; build warning count before/after.
- `--vulnerable` output (must be clean).
- ImageSharp 4: code changes needed (yes/no, what), license confirmation.
- **Note for tenant projects:** what a project copying this must now set (`Jwt__Key` everywhere
  outside Development).
- Attribution grep output (must be empty).
- Deviations and open questions.
