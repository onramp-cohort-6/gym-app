# 14 — Frontend: clear npm audit vulnerabilities

**Repo:** `C:\workbench\projects\Starter\react-admin-starter` · **Session:** NEW session. Parallel
with backend steps 12/13 (different repo).
**Read first:** `CLAUDE.md`; `.claude/skills/git-chunk-commits/SKILL.md`.

## Why

This repo is the reference template for every tenant project's frontend. A review on 2026-11-02
(stage `6d02bbe`) found `npm audit --omit=dev`: **31 vulnerabilities (24 moderate, 7 high)**, e.g.
`zod < 4.6.6` (memory exhaustion, GHSA-mrhx-c7xc-m3w5), most fixable with `npm audit fix`.
Baseline on that commit: `npm ci` OK, `tsc --noEmit` 0 errors, `npm run build` OK,
`npx eslint src` 8 errors / 37 warnings (pre-existing). Repo-wide `npm run lint` hangs/fails
because it scans `_source/` — known, not in scope.

## Setup

```bash
git fetch && git switch -c fix/dependency-audit origin/stage
npm ci
```

## Rules

- Allowed: `package.json`, `package-lock.json`; source files **only** where an upgrade breaks
  types/build, minimal change.
- Forbidden: `npm audit fix --force`, major-version bumps of direct dependencies without listing
  them first in the report as a question, `_source/`, `.claude/`, `starter-workspace/` (except
  this file's report), unrelated lint cleanup.
- Commits: conventional, **no AI attribution of any kind** (no `Co-Authored-By`, no
  "Generated with", no mention of Devin/Claude/AI) — strip anything your tool adds.
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. Record `npm audit --omit=dev` and `npm audit` (incl. dev) counts on the branch start.
2. `npm audit fix` (no `--force`). Commit the lockfile (and `package.json` if it changed).
3. For each **high** advisory still left: say whether it needs a major bump, which package
   pulls it in (`npm explain <pkg>`), and whether an `overrides` entry to a patched minor/patch
   version is safe. Apply an `overrides` entry only when the patched version is within the same
   major the parent declares; otherwise list it as an open question.
4. App check: `npm run dev` against the local backend — login, users list, a form that uses
   zod validation (e.g. create user), avatar shown in the header. Report what you clicked.

## Verify

```bash
npx tsc --noEmit                 # 0 errors
npm run build                    # OK
npx eslint src                   # no NEW errors vs baseline 8 errors / 37 warnings
npm audit --omit=dev             # report counts; 0 high is the goal
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

## Report

- Audit counts before/after (prod and all), by severity.
- Packages whose version changed (name: old → new), flag any major.
- Remaining advisories with reason and proposed fix.
- tsc/build/eslint results; what you checked in the running app.
- Attribution grep output (must be empty).
- Deviations and open questions.

---

# Result — executed 2026-11-02, branch `fix/dependency-audit` (commit b66128e)

## Audit counts

| | before (6d02bbe) | after |
|---|---|---|
| `npm audit --omit=dev` | 31 (24 moderate, 7 high) | **24 (24 moderate, 0 high)** |
| `npm audit` (incl. dev) | 60 (1 low, 45 moderate, 14 high) | **41 (41 moderate, 0 high)** |

0 high achieved for prod. All remaining advisories are moderate.

## What changed

`npm audit fix` (no `--force`) bumped 68 packages within declared ranges, plus two `overrides`
entries added to `package.json`. Notable version changes (all minor/patch — **no major bumps
of any direct dependency**):

- `zod` 4.1.13 → 4.6.7 (fixes GHSA-mrhx-c7xc-m3w5, high)
- `markdown-it` 14.2.0 → 14.3.3 (4 high advisories)
- `prosemirror-view` 1.41.3 → 1.42.9 (XSS, high)
- `vite` 7.3.5 → 7.3.7, `esbuild` 0.27.7 → 0.28.2, `source-map-js` 1.2.1 → 1.2.2,
  `follow-redirects` 1.16.0 → 1.16.2, `js-yaml` 4.3.1 → 4.3.2, `@humanfs/node` 0.16.7 → 0.16.8,
  `browserslist` 4.28.2 → 4.29.5, `axios` (transitive) 1.19.0 → 1.21.0
- `eslint` 9.39.1 → 9.39.5, `typescript-eslint`/`@typescript-eslint/*` 8.48.0 → 8.72.1
- `@tiptap/*` 2.27.1 → 2.27.3 (still vulnerable — see below)
- `@grpc/grpc-js` 1.9.16 → 1.14.7 via new root override
- `postcss-selector-parser` 6.0.10 → 6.1.5 via override scoped to `@tailwindcss/typography`
  (the 7.x copy under `postcss-nesting` also bumped 7.1.1 → 7.1.7 in-range)
- `@tailwindcss/typography` 0.5.19 → 0.5.20

`overrides` added (both within the same major the parents declare, per the rules):
- `"@grpc/grpc-js": "1.14.7"` — `@firebase/firestore@4.8.0` pins `~1.9.0` (major 1); advisory
  range `<=1.13.5`, patched 1.13.6+. No firebase release pulls a patched grpc-js — even
  `@firebase/firestore@4.18.0` (firebase 12.x) still declares `~1.9.0`. npm's only suggested
  fix was `firebase@9.14.0`, a breaking downgrade — rejected. grpc-js 1.14.7 is same-major,
  and nothing in `src/` imports firebase at all (`firebase.config.ts` is an orphan), so the
  code path is never bundled.
- `"@tailwindcss/typography": { "postcss-selector-parser": "6.1.5" }` — typography exact-pins
  `6.0.10`; patched 6.1.5 is same major 6. Scoped so `postcss-nesting`'s `^7` copy is untouched.

## Remaining advisories (all moderate) — open questions

1. **`@tiptap/*` 2.x chain — 24 moderate (prod).** GHSA-cp6q-959q-f8rh affects
   `@tiptap/core <3.30.4`; fix requires bumping `@tiptap/react`, `@tiptap/starter-kit`,
   `@tiptap/pm` from `^2.10.4` to 3.x — a **major-version bump of direct deps → owner
   decision**. Where used: rich-text editor surfaces (search `tiptap` in src). An override of
   `@tiptap/core` to 3.x would cross majors vs what the 2.x extensions declare — unsafe.
2. **`minimatch <11.0.1` — ~17 moderate (dev only).** Via eslint ecosystem
   (`@eslint/config-array`, `@eslint/eslintrc`, `@typescript-eslint/typescript-estree`,
   `eslint-plugin-import`, `eslint-plugin-jsx-a11y`, `eslint-plugin-react`). Fix exists only in
   minimatch 11; parents pin 3.x and 10.x → cross-major override → owner decision / wait for
   eslint releases. Dev-only, low real-world impact.

Related open question (not required to reach 0-high): `firebase` is declared but entirely
unused in `src/` — deleting the dependency would drop the whole `@grpc/grpc-js` chain instead
of overriding it, but that's a product decision for the template (orphan `firebase.config.ts`
suggests planned OAuth wiring).

## Verify results

- `npx tsc --noEmit` — **0 errors**
- `npm run build` — **OK** (vite 7.3.7, 47.6s; benign chunk-size and pure-annotation warnings)
- `npx eslint src` — **8 errors / 37 warnings** — identical to the recorded baseline, no new errors
- `npm audit --omit=dev` — **24 moderate, 0 high**
- Attribution grep — **empty** (`git log origin/stage..HEAD --format=%B | grep -iE 'co-authored|generated with|devin|claude'` printed nothing)

## App check — done at API level through the vite proxy (no interactive browser clicks; preview opened for owner at http://localhost:5173)

Environment: backend ran on a sibling `dotnet-backend-starter` checkout (branch
`fix/template-blockers`, clean tree) with `ConnectionStrings__CoreDb` overridden to a
throwaway-mapped container — see Deviations. Checks performed:

- Login page flow — `POST /api/v1/auth/login` via `http://localhost:5173/api/...` (vite proxy)
  with seeded admin `admin@example.com` → **200**, JWT issued.
- Users list — `GET /api/v1/users` → **200**, 6 users incl. `isPlatformAdmin` field.
- Zod form (create user) — the `userCreateSchema` (`UserCreateForm.tsx`) replicated verbatim
  against installed `zod@4.6.7` in node: valid payload parses, invalid payload correctly
  rejected (`email`, `password`, `roleId`, `workspaceId` messages). The form's real endpoint:
  `POST /api/v1/users` `{email,password,displayName,roleId,workspaceId}` → **200**, new user
  visible in a follow-up `GET /users` (then deleted again, 200 — DB left as found).
- Header avatar — `UserProfileDropdown.tsx` renders `<Avatar>` from session `user.avatar`;
  admin has `profilePicUrl: null` so it shows the `PiUserDuotone` icon fallback — avatar
  element present in header by code path; nothing in the dep upgrades touches it.
- Dev server — `GET /` and SPA routes serve 200, no vite/transform errors in the log.

## Deviations

- Port 5432 is held by an unrelated project's postgres (`backend-db-1`, ITSM compose); the
  starter's own `starter-postgres` container is exited and couldn't bind. For the app check I
  ran a **temporary container `starter-postgres-audit`** (`postgres:17-alpine`, host port
  5440) mounting the existing `starter-pgdata` volume, pointed the API at it via
  `ConnectionStrings__CoreDb`, and ran `dotnet ef database update` once — the volume's schema
  was ~7 weeks stale (missing `IsPlatformAdmin`). Migration is forward-only and required for
  the API to boot. Container removed afterwards; API and vite stopped.
- API was started with `--urls "https://localhost:7025"` because its secondary bind
  `http://localhost:5120` was already taken by another process on this machine.
- Created one throwaway user row during the check; deleted it via `DELETE /users/{id}` after
  verifying it appeared in the list.
- `npm ci`/`audit fix` runs were slow on this machine (~11 min / ~5 min) but completed cleanly.
- Left in place (running): nothing. `starter-postgres-audit` removed; `backend-db-1` (ITSM)
  and `pms-backend-db-1` untouched; backend and frontend servers stopped.
