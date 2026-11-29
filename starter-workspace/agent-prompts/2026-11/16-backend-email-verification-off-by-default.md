# 16 — Backend: email verification off by default; rebuild Plan.md as one-feature-per-phase

**Repo:** `C:\workbench\projects\Starter\dotnet-backend-starter` · **Session:** NEW session.
Backend sessions share the main checkout — make sure no other backend session is running.
**Read first:** `CLAUDE.md` ("Domain Model" → `AppSettings`, "Persistence", "Delivery Roadmap");
`Plan.md` (whole file); `starter-workspace/agent-prompts/2026-11/13-backend-file-storage-fixes.md`
(untracked — it becomes a phase, see item 2); `.claude/skills/git-chunk-commits/SKILL.md`.

## Why

1. `CoreDbContext.cs` seeds the `AppSettings` singleton with `RequireEmailVerification = true`, but
   email is a logging stub by default (`Email:Provider` = `Logging`) and the frontend has **no**
   verify-email page, banner or resend button. On a fresh project nobody can verify, so every
   `IRequireVerifiedEmail` command returns 403 `Auth.EmailNotVerified`: enable/confirm MFA, update
   security, revoke sessions, deactivate account. Owner decision (2026-11-02): **verification off
   until real email sending and the verification screens exist.**
2. `Plan.md` is 1 900 lines, mostly finished phases. The starter is **not deployed** — it is the
   reference template tenant projects copy, and each project owns its own deployment. Owner
   decision (2026-11-02): **remove the done phases, drop the starter-deployment phases, and plan
   what's left as one feature per phase**, each shipped as its own tagged release of the starter.

## Setup

```bash
git fetch && git switch -c chore/email-verification-off-and-plan origin/stage
```

## Rules

- Allowed: `Core.Infrastructure/Persistence/CoreDbContext.cs` (the seed value only), one new
  migration, `Core.Test/**`, `Plan.md`, `CLAUDE.md`, `README.md`.
- Forbidden: `EmailVerificationBehavior`, handlers, controllers, the `IRequireVerifiedEmail`
  markers (the gate stays, it's just off), `deploy/`, `PROGRESS.md`, `.claude/`,
  `starter-workspace/` (except this file's report), `pms-plan.md`.
- Migration: **yes, exactly one** — `SeedRequireEmailVerificationOff` (data-only, `UpdateData`).
- Commits: conventional, one per item, **no AI attribution of any kind** (no `Co-Authored-By`, no
  "Generated with", no mention of Devin/Claude/AI) — strip anything your tool adds.
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **Seed `RequireEmailVerification = false`.** Change the seed in `CoreDbContext`, add the
   migration (both `--project` and `--startup-project`). Check `Down()` restores `true`.
   `MfaFeatureEnabled` is out of scope — don't change it, but say in the report what it is seeded
   to and whether it causes the same "can't use it without a real provider" problem.
   Tests: any test that relies on the old default (email-verification gating tests) must now set
   `RequireEmailVerification = true` explicitly; add one test that a fresh database has it `false`
   and that an unverified user can then enable TOTP MFA.

2. **Rebuild `Plan.md`.**
   - **Keep** (tidy, don't rewrite): the title/intro, "Branch strategy", "Resolved Decisions Log",
     both "Standing rule" sections. Fix phase numbers they mention to the new numbering, or drop
     a number when the phase no longer exists.
   - **Replace** "Phase summary" with a short **"Already built"** section: one line per finished
     phase (old 1–8.8 and 19, plus the 2026-11-02 template fixes: JWT key guard, patched packages,
     SkiaSharp image processing, fake social sign-in removed, verification off by default) —
     what it delivered, no detail. Point to git history for the full record.
   - **Delete** every finished phase section (old 1, 2, 3, 4, 5, 6, 7, 8, 8.5, 8.7, 8.8, 19) and the
     starter-deployment phases (old 9 staging, 10 initial production launch, 22 full production
     rollout). Add one line under "Already built": deployment is per tenant project; the
     `deploy/staging/` stack and its workflow stay in the repo as a reference example.
   - **Re-plan what's left, numbered from 1, exactly one feature per phase**, in this order unless
     a dependency forces otherwise (say so in the report):
     1. File storage fixes — serve local uploads, delete only our own files, dispose the S3 client
        (take the content from the step 13 prompt file).
     2. Email verification flow — verification email with a link (`App:FrontendBaseUrl`),
        frontend verify-email route calling `POST /api/v1/auth/verify-email`, "verify your email"
        banner + resend (`POST /api/v1/account/email/resend-verification`); the project turns
        `RequireEmailVerification` on once its email provider is configured.
     3. Forgot / reset password — the frontend already calls `POST /forgot-password` and
        `POST /reset-password`, which don't exist (404): reset-token table (hashed, short expiry,
        single use), two endpoints, the reset email, revoke all sessions on reset, rate-limited,
        no user enumeration (same response whether the email exists or not).
     4. Cloudflare R2 storage — real round-trip against a bucket (old 11, minus anything already done).
     5. Username as alternate login identifier (old 12).
     6. Phone number & SMS (old 14).
     7. Push notifications (old 15).
     8. Two-factor authentication rollout (old 16).
     9. Social login — Google first; GitHub/Facebook as their own later phases if wanted (old 17;
        note the frontend's placeholder buttons were removed on 2026-11-02).
     10. WhatsApp channel (old 18).
     11+. Old 20 "Multi-tenant SaaS essentials": check which of its features already exist
        (workspace invites do); every remaining feature becomes **its own** phase.
     Last. Security checkup & hardening audit (old 21).
   - **Every phase uses the same shape:** Goal (2–3 lines) · Scope — backend / frontend ·
     Out of scope · Depends on · Exit criteria. Carry over the useful design detail and decisions
     from the old phase text (security rules, data model, endpoint shapes); drop status logs,
     dated narration and production-rollout steps. Exit criteria always: tests green,
     `docs-sync` + `api-collection-sync` run, **tagged release of the starter**. Never "shipped to
     production" — the starter isn't deployed.
   - Remove stale facts while you're there (e.g. ImageSharp is gone — SkiaSharp now).
   - End with a small table **old phase → new phase** so older references can be traced.

3. **Docs.** `CLAUDE.md` "Delivery Roadmap" table and any roadmap list in `README.md` → the new
   phases (short: number, name, status). Wherever `AppSettings` / `RequireEmailVerification` is
   described, say it is seeded `false` and turned on per project once real email is configured.

## Verify

```bash
dotnet build
dotnet test                      # all green; report counts (baseline 479)
dotnet ef migrations has-pending-model-changes --project Core.Infrastructure --startup-project Core.Api   # no changes
wc -l Plan.md                    # report before/after
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

Apply the migration only to a throwaway database, never to `starter-db` or another project's DB.

## Report

- Per item: done / partial / skipped — commit hash — one line.
- Migration name and what `Up`/`Down` do.
- **Note for tenant projects:** this migration overwrites the singleton row — porting it into a
  project whose admin already chose a value would reset that choice; say how a tenant port
  should handle it.
- `MfaFeatureEnabled` seed value and your assessment.
- The new phase list (number + name) and any order change with its reason.
- Test counts before/after; `Plan.md` line count before/after.
- Attribution grep output (must be empty).
- Deviations and open questions.
