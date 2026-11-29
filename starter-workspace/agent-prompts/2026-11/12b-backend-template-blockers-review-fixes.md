# 12b — Backend: review fixes for step 12 (replace ImageSharp with SkiaSharp)

**Repo:** `C:\workbench\projects\Starter\dotnet-backend-starter` · **Session:** SAME session as
step 12, same branch `fix/template-blockers`.
**Read first:** your own step 12 report; `CLAUDE.md` ("File Storage").

## Review result for step 12

Verified independently: 475/475 tests, 0 errors, `--vulnerable` clean, JWT guard correct
(including the eager resolve before the seeder — accepted). **One blocker, confirmed:** with
ImageSharp 4.1.3, `dotnet build -c Release` fails with "No Six Labors license found", so the
`Dockerfile` and `docker compose up --build` no longer work out of the box, and every tenant
project copied from this template would need its own Six Labors license key.

**Owner decision: replace ImageSharp with SkiaSharp (MIT).** No license key anywhere, ever.
ImageSharp 3.1.12 is not an option (its advisories are in decoding, and avatar upload decodes
user input).

## Rules

- Allowed: `Core.Infrastructure/FileStorage/ImageProcessor.cs`, `Core.Infrastructure/Core.Infrastructure.csproj`,
  `Core.Test/**` (incl. its csproj), `Dockerfile` (only if a native dependency needs it),
  `README.md`, `CLAUDE.md`, `Core.Application/Common/Options/ImageProcessingOptions.cs` +
  `appsettings.json` (only for item 1's pixel limit).
- Forbidden: everything else; no change to `IImageProcessor`, handlers, error codes or the HTTP contract.
- Migration: **no**.
- Commits: conventional, one per item, **no AI attribution of any kind** — strip anything your tool adds.
- Push the same branch only. No merge, no PR, no push to `stage`.

## Items

1. **Swap the implementation.** Replace `SixLabors.ImageSharp` with `SkiaSharp` (latest stable;
   check nuget.org — 4.154.0 at the time of writing) plus `SkiaSharp.NativeAssets.Linux.NoDependencies`
   (same version) so the Linux container needs no extra system packages. Keep `ImageProcessor`'s
   behaviour identical:
   - magic-byte check first (unchanged code), decode failure → `Avatar.InvalidImage` (same message);
   - **before decoding pixels**, read dimensions with `SKCodec` and reject anything over a pixel
     limit (new option `ImageProcessing:MaxSourcePixels`, default 40 000 000) with
     `Avatar.InvalidImage` — a decompression-bomb guard ImageSharp gave us partly for free;
   - resize only when larger than `MaxWidthPx`/`MaxHeightPx`, keep aspect ratio (ImageSharp `ResizeMode.Max`),
     good-quality sampling;
   - output WebP at `WebPQuality`, no metadata (Skia re-encode drops EXIF — confirm in a test);
   - EXIF orientation: ImageSharp did **not** auto-orient; keep parity (don't rotate) and say so
     in the report — the owner can ask for auto-orient later;
   - animated GIF/WebP: first frame only — document it in a code comment;
   - dispose every `SKCodec`/`SKBitmap`/`SKImage`/`SKData`.
   Remove the ImageSharp package and its csproj comment (which was also wrong: 3.x was already
   Split License, not Apache-2.0).

2. **Tests.** Move test-image generation in `AvatarUploadTests` / `AvatarManagementTests` from
   ImageSharp to SkiaSharp; remove ImageSharp from `Core.Test`. Add: an image over the pixel
   limit → `Avatar.InvalidImage`; an oversized image → output within max dimensions with the
   aspect ratio kept; a JPEG carrying EXIF → output has no EXIF; output decodes as WebP.

3. **Docs.** README/CLAUDE.md: remove the Six Labors license requirement you added in step 12;
   mention SkiaSharp (MIT) for image processing and the new `ImageProcessing:MaxSourcePixels` key.

## Verify

```bash
dotnet build                                   # 0 errors; report warnings (expect the 4 SixLabors ones gone)
dotnet build -c Release                        # must succeed with NO license key
dotnet test                                    # all green; baseline 475
dotnet list package --vulnerable --include-transitive   # clean
git grep -n -i 'sixlabors\|imagesharp'          # nothing left (except git history)
docker build --target runtime -t starter-api-check .   # if Docker is available: must succeed
# if Docker is available: run that image with throwaway Postgres + Jwt__Key, upload an avatar through
# /swagger (or curl) and confirm 200 — proves the Linux native Skia library loads in the container
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

## Report

- Per item: done / partial / skipped — commit hash — one line.
- Release build result; Docker build + in-container upload result (or why skipped).
- Test counts before/after.
- Behaviour differences vs ImageSharp you noticed (output size, quality, GIF handling).
- Attribution grep output (must be empty).
- Deviations and open questions.
