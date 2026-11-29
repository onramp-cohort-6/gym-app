# 19 — Frontend: "Coming soon" for unfinished features; README for inheriting apps; skills

**Repo:** `C:\workbench\projects\Starter\react-admin-starter` · **Session:** NEW session.
Parallel with backend step 20 (different repo, no shared files).
**Read first:** `CLAUDE.md` (all of it); backend `..\dotnet-backend-starter\Plan.md` (the 19 planned
phases — that is the list of what is NOT built yet) and `..\dotnet-backend-starter\CLAUDE.md`
("API Endpoints", "Forced credentials rotation", "AppSettings"); `.claude/skills/*/SKILL.md`.

## Why

This repo is the reference template every tenant project's frontend is copied from. Some screens
look finished but do nothing yet, because the backend feature isn't built or the starter ships a
logging-only provider (email, SMS, WhatsApp, push all just log to the console by default). A user —
or a recruiter watching a demo — clicks them and gets a 404, a silent no-op, or a code that never
arrives. Owner decision (2026-11-03): **every feature that isn't usable yet shows "Coming soon"
instead of pretending to work**, and each inheriting app can switch a feature on in one place once
it builds or configures it.

## Setup

```bash
git fetch && git switch -c feat/coming-soon-and-docs origin/stage
```

If `stage` has uncommitted changes in this checkout, stop and report — don't carry someone
else's work onto your branch. Leave `starter-workspace/agent-prompts/*` untracked.

## Rules

- Allowed: `src/configs/` (new feature-flag config), `src/features/**`, `src/components/**` or another
  existing non-kit shared folder for one small reusable "Coming soon" badge/notice, `src/routing/**`
  (only if a route must render the notice), `README.md`, `CLAUDE.md`, `plan.md`.
- Forbidden: `src/kit/`, `src/core/`, `_source/`, `package.json`, `.claude/` (skills are run, not edited),
  any backend file. Never delete a feature — hide its action behind the flag, keep the code.
- No new dependencies.
- Commits: conventional, one per item, **no AI attribution of any kind** — strip anything your tool adds.
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **Inventory first (no code yet).** Walk every route, page, menu entry, button, form and settings tab
   and classify each user-facing feature as:
   - **works** — backend endpoint exists and does the job with the starter's defaults;
   - **coming soon** — backend not built (404 / no endpoint), or it depends on a provider that is
     logging-only by default, or it shows hardcoded demo data pretending to be real.
   Known candidates to check (verify each, don't assume): forgot / reset password (frontend calls
   `/forgot-password`, `/reset-password` — 404); sign up (does it work end to end?); email
   verification UI; **inviting a user by email** (the invite is created but no email is sent — say
   what the screen does with the invite link today); SMS / WhatsApp / push / email MFA channels and
   any "verify phone" flows; Cloudflare R2 storage setup; username login; social login; billing page;
   dashboard analytics (hardcoded demo data); any settings tab or menu entry pointing at a page that
   doesn't exist (e.g. the `/settings/theme` call that 404s). Write the table into the report:
   feature · where in the UI · why coming soon · which Plan.md phase builds it.

2. **One switch per feature.** Add `src/configs/features.config.ts`: a typed map
   `featureKey → { status: 'available' | 'comingSoon', phase?: number, note: string }`, one entry per
   coming-soon feature from item 1, with a comment at the top telling an inheriting app to flip a
   feature to `'available'` once its backend phase is built or its provider is configured. Plus a tiny
   `isFeatureAvailable(key)` helper. No env vars — a plain config file the project edits.

3. **"Coming soon" in the UI.** One small reusable component (badge + optional tooltip/notice), styled
   with existing kit components only. For each coming-soon feature:
   - buttons/menu items/channels: disabled with a "Coming soon" badge — not hidden, so the demo shows
     the roadmap;
   - links to pages that don't work yet (e.g. "Forgot password"): render the notice instead of the
     broken flow, or route to a small coming-soon page — your call, be consistent;
   - demo-data views (dashboard analytics): a visible "Demo data" / "Coming soon" label;
   - no API call is made for a coming-soon feature (no more 404s from it in the network log).
   Everything marked **works** stays exactly as it is.

4. **README for inheriting apps.** Restructure `README.md` so a developer who just copied this starter
   into a new project reads, top to bottom: what this is · what works today · what is "Coming soon"
   (the table from item 1, linking `features.config.ts`) · **"Using this starter in your project"** —
   a numbered checklist: rename the app (title, logo, `package.json` name), set `VITE_API_BASE_URL`,
   point the dev proxy at your API, sign in as `admin@example.com` / `Admin@1234` and complete the
   forced email + password change, switch a feature on in `features.config.ts` when its backend phase
   lands, keep `src/kit` and `src/core` untouched, how to pull later starter updates · then the
   existing architecture/commands reference. Keep it accurate — every claim must match the code.

5. **CLAUDE.md.** Add the feature-flag rule (new unfinished feature → add it to `features.config.ts`
   as `comingSoon`; never ship a button that 404s), the coming-soon component, and fix anything item 1
   showed is out of date.

6. **Run the repo's skills** and fix what they find inside the allowed files (list anything outside
   them as follow-ups): `arch-audit` (new code must follow the feature anatomy and rules), `build-ops`,
   `api-client-sync` (report-only for anything backend-side), `docs-sync` last. Report each skill's
   findings and what you did about them.

## Verify

```bash
npx tsc --noEmit                 # 0 errors
npm run build                    # OK
npx eslint src                   # no NEW errors vs stage baseline (8 errors / 37 warnings)
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

Manual (or describe for the owner if you can't drive a browser), against the API already running on
`https://localhost:7025`: every coming-soon item shows the badge/notice and makes no request; every
"works" feature still works; sign-in → forced credentials change → dashboard unchanged.

## Report

- Per item: done / partial / skipped — commit hash — one line.
- The inventory table (works / coming soon, with reasons and phases).
- Each skill's findings and what was fixed vs left as follow-up.
- tsc/build/eslint results; what you checked manually.
- Attribution grep output (must be empty).
- Deviations and open questions.
