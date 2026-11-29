# 21 — Frontend: user-facing wording for "Coming soon"

**Repo:** `C:\workbench\projects\Starter\react-admin-starter` · **Session:** NEW session.
**Read first:** `CLAUDE.md` (feature-flag rule, ComingSoon component); `src/configs/features.config.ts`;
`src/components/ComingSoon/`; `.claude/skills/git-chunk-commits/SKILL.md`.

## Why

Step 19 added "Coming soon" flags. Each entry has one `note`, and the UI shows it **verbatim** to the
user — plus a "Backend phase N" tag. The notes are written for developers, e.g. on `/forgot-password`
a user (or a recruiter watching a demo) reads: *"The configured endpoint (POST /api/v1/forgot-password)
doesn't exist on the backend yet — this page would 404."* Endpoints, 404s, `AppSettings`, phase numbers
and "left over from the template" don't belong on screen. Owner decision (2026-11-03): **users see a
short, friendly message; the technical reason stays in the config for developers.**

## Setup

```bash
git fetch && git switch -c fix/coming-soon-wording origin/stage
```

If this checkout has uncommitted changes, stop and report. Leave `starter-workspace/agent-prompts/*` untracked.

## Rules

- Allowed: `src/configs/features.config.ts`, `src/components/ComingSoon/**`, call sites of the
  ComingSoon components / `isFeatureAvailable` / `featureFlag` (only to pass the new field), `CLAUDE.md`,
  `README.md` (only where they describe these fields).
- Forbidden: which features are flagged and their status — **wording only**, no behaviour change;
  `src/kit/`, `src/core/`, `_source/`, `package.json`, `.claude/`.
- Commits: conventional, one per item, **no AI attribution of any kind** — strip anything your tool adds.
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **Split the field.** In `FeatureFlag` replace `note` with:
   - `message: string` — what the user sees. One short sentence, plain language, no jargon, no
     endpoint/HTTP/config/phase talk, no blame ("left over", "would 404"). Pattern: *what* + *coming
     soon* (+ optional "meanwhile" hint when one exists). Examples:
     - forgot / reset password: "Password reset is coming soon. Contact your administrator if you can't
       sign in."
     - email invite: "Sending invitations by email is coming soon."
     - SMS / WhatsApp / push / email codes: "Sign-in codes by SMS are coming soon. Use an authenticator
       app for now." (adapt per channel)
     - dashboard / changelog demo: "Sample data — live figures are coming soon."
     - role deletion: "Deleting roles is coming soon."
   - `devNote: string` — the current technical text, kept as-is (it's useful to an inheriting
     developer). Never rendered. Keep `phase?` in the config, but don't render it either.
   Update the `comingSoon(...)` helper signature accordingly, and the top-of-file comment so an
   inheriting app knows which field is shown and which is for them.

2. **Render only the user text.** `ComingSoonBadge` tooltip and `ComingSoonNotice` show `message` only.
   Remove the "Backend phase N" tag from the UI. The badge label stays "Coming soon"; for demo-data
   views the label may read "Sample data" — be consistent across the two demo views.

3. **Docs.** CLAUDE.md / README: describe `message` (shown, user-friendly) vs `devNote` (developer
   reason, never shown) and the wording rule from item 1, so future flags follow it.

## Verify

```bash
npx tsc --noEmit                 # 0 errors
npm run build                    # OK
npx eslint src                   # no NEW errors vs stage baseline (8 errors / 37 warnings)
git grep -n -iE "endpoint|404|AppSettings|phase [0-9]|left over" -- src/configs/features.config.ts   # only inside devNote strings / comments
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

Manual (or describe for the owner if you can't drive a browser), app on `http://localhost:5173`:
`/forgot-password`, Settings › Two-Factor, add-member dialog, dashboard, roles table — each shows the
friendly message and no phase tag; nothing else changed.

## Report

- Per item: done / partial / skipped — commit hash — one line.
- A table: feature key · new `message` (so the owner can review the wording in one place).
- tsc/build/eslint results; what you checked manually.
- Attribution grep output (must be empty).
- Deviations and open questions.
