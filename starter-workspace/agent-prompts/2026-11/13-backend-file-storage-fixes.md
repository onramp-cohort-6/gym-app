# 13 — Backend: file storage fixes (serve local uploads, delete only our own files)

**Repo:** `C:\workbench\projects\Starter\dotnet-backend-starter` · **Session:** NEW session,
**after step 12 is merged into `stage`** (both touch `Program.cs`).
**Read first:** `CLAUDE.md` ("File Storage", "Known Patterns to Preserve");
`.claude/skills/git-chunk-commits/SKILL.md`.

## Why

This repo is the reference template for every tenant project. A storage review on 2026-11-02
(stage `9d5b741`) found:

1. **Local uploads are never served.** `LocalFileStorageService` writes to
   `FileStorage:Local:BasePath` (`wwwroot/uploads/avatars`) and returns
   `FileStorage:Local:BaseUrl` + file name (`/uploads/avatars/<file>.webp`), and the frontend's
   Vite dev server proxies `/uploads` to the API — but `Program.cs` has **no** `UseStaticFiles`
   (or `MapStaticAssets`) anywhere. With the default `Local` provider every avatar and integration
   icon URL is a 404. Confirm this on a running API before fixing.
2. **`DeleteAsync` trusts whatever URL it is given.** Both providers take `url.Split('/').Last()`
   as the file name/key. The URL comes from `User.ProfilePicUrl` / `AppIntegration.Img`, and
   `ProfilePicUrl` is **free text** in `CreateUserCommand` / `UpdateUserCommand` (platform-admin
   only). So:
   - Local on Windows: a stored URL like `/x/..\..\appsettings.json` → last segment contains
     backslashes → `Path.Combine` walks out of `BasePath` → the next avatar upload/delete deletes
     that file.
   - Cloudflare: a URL pointing anywhere whose last segment equals another object's key deletes
     that object from our bucket.
3. `CloudflareFileStorageService` creates an `AmazonS3Client` per call and never disposes it.

## Setup

```bash
git fetch && git switch -c fix/file-storage origin/stage
```

## Rules

- Allowed: `Core.Api/Program.cs`, `Core.Infrastructure/FileStorage/**`,
  `Core.Application/Common/Options/FileStorageOptions.cs`, `Core.Test/**`, `README.md`,
  `CLAUDE.md`.
- Forbidden: handlers, controllers, validators, migrations, `.claude/`, `starter-workspace/`.
  Do **not** change the `CreateUser`/`UpdateUser` contract (`ProfilePicUrl` stays accepted) —
  raise it as an open question instead.
- Migration: **no**.
- Commits: conventional, one per item, **no AI attribution of any kind** (no `Co-Authored-By`, no
  "Generated with", no mention of Devin/Claude/AI) — strip anything your tool adds.
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **Serve local uploads.** Only when `FileStorage:Provider` is `Local`: serve the directory
   `FileStorage:Local:BasePath` (resolved to a full path, created if missing) at request path
   `FileStorage:Local:BaseUrl` with a `PhysicalFileProvider` — don't assume it lives under
   `wwwroot`. Place it so the existing security headers still apply. Serve only `.webp`
   (`ContentTypeProvider` with just that mapping; everything else 404), and no directory browsing.
   Test: upload an avatar through the real HTTP pipeline (or the closest the test infra allows —
   say which), then `GET` the returned URL → 200 `image/webp`; a non-existent file → 404.

2. **Delete only files we own.** In both providers, before deleting:
   - the URL must start with the provider's own base (`Local.BaseUrl` / R2 `PublicBaseUrl`,
     compared case-insensitively, trailing slash normalised);
   - the remainder must be a single safe file name: matches `^[A-Za-z0-9_\-]+\.webp$`
     (that's what both upload handlers generate: `{guid:N}_{unix}.webp`,
     `integration_{guid:N}_{unix}.webp`);
   - Local: additionally check the combined full path is still inside `BasePath`.
   Otherwise: log a warning (no file contents/secrets) and return without deleting — the caller's
   flow continues, same as today's "already gone" behaviour. Put the check in one shared helper,
   not duplicated.
   Tests: own URL → deleted; `/uploads/avatars/..\..\x.webp`, `/uploads/avatars/../x.webp`,
   `https://evil.example/<real-key>.webp`, empty string → nothing deleted, no exception.

3. **Dispose the S3 client** in `CloudflareFileStorageService` (`using`), no behaviour change.

## Verify

```bash
dotnet build
dotnet test                      # all green; report counts (baseline = stage after step 12)
dotnet run --project Core.Api    # Development, Local provider:
#   upload an avatar via /swagger, open the returned URL → image shows; /uploads/avatars/nope.webp → 404
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

## Report

- Per item: done / partial / skipped — commit hash — one line.
- Item 1: did you reproduce the 404 first? (yes/no, how)
- Test counts before/after.
- Not tested: the Cloudflare provider against real R2 (no credentials) — say what you covered instead.
- Open question for the owner: should `ProfilePicUrl` stay writable as free text in
  Create/UpdateUser, or only be set by the avatar upload endpoints?
- Attribution grep output (must be empty).
- Deviations and open questions.
