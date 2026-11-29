# 20 — Backend: README for inheriting apps; CLAUDE.md; run-starter.bat; skills

**Repo:** `C:\workbench\projects\Starter\dotnet-backend-starter` · **Session:** NEW session.
Parallel with frontend step 19 (different repo, no shared files).
**Read first:** `CLAUDE.md`, `README.md`, `Plan.md` (all of them); `run-starter.bat`;
`.claude/skills/*/SKILL.md`.

## Why

This repo is the reference template every tenant project's backend is copied from. A developer who
copies it today has to dig through a ~1 600-line README to learn what they must do first, what
already works, and what is still "Coming soon" (the 19 phases in `Plan.md`). Owner decision
(2026-11-03): **the README must tell an inheriting app exactly what to do**, CLAUDE.md must match the
code, and the repo's own skills must be run over the result.

`run-starter.bat` was rewritten on 2026-11-03 and is **uncommitted in this checkout on `stage`**: paths
are now relative to the script, the starter gets its own Postgres container on port 5440 (so it never
talks to another project's database on 5432), migrations are applied, the API binds 7025 only, and
anything already running is reused. It was run successfully on this machine.

## Setup

```bash
git status                       # expect only run-starter.bat modified (+ untracked agent-prompts)
git switch -c docs/inheritor-readme   # carries run-starter.bat onto the branch
```

If anything else is uncommitted, stop and report. Leave `starter-workspace/agent-prompts/*` untracked.

## Rules

- Allowed: `README.md`, `CLAUDE.md`, `run-starter.bat`, `docker-compose.yml` (only if the README's
  local-run instructions need it to match the script), `bruno/**`, `postman/**`, `Core.Test/**` (only
  for fixes the `test-maintenance` skill finds).
- Forbidden: application code (`Core.Api`, `Core.Application`, `Core.Domain`, `Core.Infrastructure`) —
  if a skill finds a code problem, report it as a follow-up, don't fix it here; `Plan.md` (link to it,
  don't rewrite it); `.claude/` (skills are run, not edited); `starter-workspace/` (except this file's
  report); `pms-plan.md`.
- No migration.
- Commits: conventional, one per item, **no AI attribution of any kind** — strip anything your tool adds.
  First commit: the owner's `run-starter.bat` as-is (`chore: run-starter.bat uses its own DB container,
  applies migrations, reuses running services`).
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **Commit `run-starter.bat`** unchanged (see Rules). Read it and check every claim it prints is true
   (ports, container name, credentials, the forced credentials change); fix only real mistakes, in a
   separate commit.

2. **README for inheriting apps.** Put a new section at the very top, before the existing reference
   material: **"Using this starter in your project"**, a numbered checklist an inheriting app follows on
   day one, every step accurate to the code:
   - copy/rename (solution/project names, namespaces if they want, `Jwt:Issuer`/`Audience`, DB name);
   - required configuration outside Development: `Jwt__Key` (≥ 32 bytes — the app refuses to start
     without it), `Seed__AdminEmail` / `Seed__AdminPassword`, `ConnectionStrings__CoreDb`,
     `Cors__AllowedOrigins`;
   - run locally (`run-starter.bat`, or the manual steps) and apply migrations;
   - first sign-in: `admin@example.com` / `Admin@1234` in Development → forced change of **both**
     email and password before anything else works;
   - what is off by default and how to turn it on: `RequireEmailVerification` (seeded false),
     providers that only log by default (email → Resend, SMS/WhatsApp → Twilio, push → Firebase,
     storage → Cloudflare R2) — where each is switched (`*:Provider` config + the Integrations page);
   - **porting into an existing project's database**: data migrations that overwrite rows
     (`SeedRequireEmailVerificationOff`, the `MustChangeCredentials` flag set on admin `…0100` by
     `AddMustChangeCredentials`) — what to do so a production admin isn't reset or forced again;
   - how to take later starter updates (tags, one phase per release, read the release notes).
   Then **"What works today"** (short list) and **"Coming soon"** — the 19 phases from `Plan.md` as a
   short table (phase · feature · one line), linking `Plan.md` for detail. Keep the existing reference
   sections below, but cut anything duplicated or no longer true (e.g. removed features, old phase
   numbers, ImageSharp, tenants). Report the README line count before/after.

3. **CLAUDE.md.** Make it match the code: fix anything outdated you found (DI list, endpoints, roadmap,
   config keys). Add a short "Starter vs inheriting app" note: what an inheriting project is expected to
   change vs keep, and that unfinished features stay "Coming soon" until their phase ships.

4. **Run the repo's skills** and act on them within the allowed files (everything else → follow-ups in
   the report): `arch-audit` (report-only here), `test-maintenance` (fix only stale/broken tests),
   `api-collection-sync` (Bruno + Postman must match the controllers — including
   `POST /api/v1/account/credentials/initial`), `docs-sync` last. Report each skill's findings and what
   you did about them.

## Verify

```bash
dotnet build
dotnet test                      # all green; report counts (baseline 491)
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

Follow your own README checklist once, on a **throwaway** database (never `starter-db`, which the
running demo uses, or another project's DB) — every step must work as written. Don't stop or restart
the API already running on 7025.

## Report

- Per item: done / partial / skipped — commit hash — one line.
- README line count before/after; the new top-level outline.
- Each skill's findings and what was fixed vs left as follow-up (with file:line for code findings).
- Test counts before/after.
- Attribution grep output (must be empty).
- Deviations and open questions.
