# React Admin Starter

The reference frontend for the Starter platform — a React 19 admin app wired to a real .NET backend (API at `https://localhost:7125` in this repository). Every tenant project's frontend is copied from this repo, so it doubles as both the working app and the pattern library: auth, users, roles, permissions, workspaces, notifications, activity logs, account settings, dashboard — all built on the same feature anatomy described below.

There is no mock layer (`enableMock: false` in `src/configs/app.config.ts`) — every screen talks to the real API.

## What works today

Everything in this list works end-to-end against the backend's default dev setup — no extra providers or config needed:

- **Sign in / sign out / session refresh** — JWT access token + rotating HttpOnly refresh-cookie session.
- **Sign up** — `POST /api/v1/auth/register` creates the account, then you sign in.
- **First-run credential rotation** — the seeded admin (`admin@example.com` / `Admin@1234`) must change both its email and its password before anything else; the app routes to `/force-change-credentials` automatically.
- **Dashboard** — the landing page. Its analytic charts are demo data (see below).
- **Users** — list, detail, create, edit, deactivate, plus the all-workspaces user console for platform admins.
- **Roles & Permissions** — role CRUD, permission assignment, per-user permission views.
- **Workspaces** — create, list, switch (per session — two devices can sit in different workspaces), member management.
- **Notifications** — real-time in-app inbox over SignalR, compose (in-app, plus WhatsApp when the WhatsApp service is active), sent history, mark read/unread.
- **Activity log** — admin and per-account audit trails.
- **Jobs** — platform-admin console for the background job engine. `/jobs` lists the registered jobs (KPIs, period filter, trigger now with confirmation), `/jobs/:key` shows one job (schedule with a cron builder, run history, KPIs) and `/jobs/:key/runs/:runId` shows one run (live status, progress, streamed logs, log export). Files: `src/features/jobs/` (page, `JobDetail/`, `JobRunDetail/`, `hooks/jobPresentation.ts` for status/format helpers, with a neutral fallback for unknown job names), `src/infrastructure/api/jobApi.ts`, `src/hooks/useJobRunStream.ts`, shared UI in `src/components/ledger/` and `src/components/PeriodSelect/`. API: `GET /jobs[?from&to]`, `GET /jobs/{key}`, `PUT /jobs/{key}/schedule`, `POST /jobs/cron/describe`, `GET /jobs/{key}/runs`, `POST /jobs/{key}/trigger`, `GET /jobs/runs/{runId}`, `GET /jobs/runs/{runId}/logs[/export]` (all under `/api/v1`). Real-time: SignalR hub `/api/v1/hubs/jobs` (`JoinJobs`, `JoinRun`/`LeaveRun`; events `job.run.status`, `job.run.progress`, `job.run.logs`), with a 30-second safety refetch. Gate: route and nav authority `['super_admin']` (the hub and every endpoint are platform-admin only server-side).
- **Email verification and password reset by emailed code (S9/S10)** — when the platform requires verification and the email service is active, an unverified user is sent to `/verify-email` (6-digit code, resend with cooldown, "Wrong email?" correction, sign out); the sign-in page shows "Forgot password" only when the public settings report `passwordResetByEmail`, and `/forgot-password` then `/reset-password` use the emailed code. The sign-in gate itself is a platform switch (default off).
- **Account settings** — profile, security (password/email change), two-factor (authenticator app with QR code, plus Email/SMS/WhatsApp/Push while the backend offers them) with recovery codes, session list/revocation, notification preferences, language (English), integrations registry (platform admin), workspace membership view.
- **Theme preferences** — mode/schema/direction/layout persist locally via the theme store.

## Coming soon — unfinished features are labeled, not hidden

Some UI exists ahead of its backend or ahead of a configured provider. Owner decision (2026-11-03): **every feature that isn't usable yet shows "Coming soon" instead of pretending to work** — the control stays visible (so a demo still shows the roadmap), is disabled or replaced by a notice, and makes **no API call**.

One switch per feature lives in [`src/configs/features.config.ts`](src/configs/features.config.ts). Flip an entry to `'available'` once its backend phase is built or its provider is configured. The badge/notice components are in `src/components/ComingSoon/`.

Each entry has a `message` — the only text users see (badge tooltip, notice body). Keep it to one short friendly sentence in plain language: _what_ + _coming soon_, with an optional "meanwhile" hint when one exists — never endpoints, HTTP codes, config keys, phase numbers, or blame. The technical reason goes in `devNote`, which is never rendered (the table below is that developer view).

| Feature | Where in the UI | Why it's coming soon | Backend phase |
|---|---|---|---|
| Email verification gate switch | Platform page: switch `forceEmailVerificationAtSignIn` | Off by default on purpose: while on, unverified users are blocked until they enter the emailed code, so turn it on only once email works and users were told | 9 |
| OTP verification page | `/otp-verification` (notice replaces the form) | Leftover template page — simulated success on a timer, no endpoint. Real MFA verify lives at `/mfa-verify` | — |
| Social sign-in | "Continue with Google" appears only when the public settings flag `googleSignIn` is on; the Connected accounts tab shows this notice until then | Backend needs `GoogleSignIn:ClientId`; the real Google round-trip is not verified yet | 9 |
| MFA — SMS / WhatsApp / Push / Email channels | Settings › Two-Factor (listed, Enable disabled with a "Currently unavailable" note) | Not a static flag: a channel is offered only while `GET /me/policy` says its delivery service is active (a real provider is configured). SMS/WhatsApp need Twilio, Push needs Firebase and a registered device, Email needs the email service; no API call fires for an unavailable channel | 2 / 6 / 7 / 10 |
| Notify by Email / SMS | Compose form (disabled) | Internal (in-app) delivery works; these are stored but not delivered yet | 2 / 6 |
| Notify by WhatsApp | Compose form (checkbox shown only while the backend reports the WhatsApp service active) | Sent by the backend outbox with retry; needs Twilio credentials | 10 |
| Push devices | Settings › Push devices (notice replaces the list) | The device list/remove/test endpoints are built, and browser registration (permission, FCM token, service worker, foreground toast) is built, but no real Firebase send or registration has been run (no credentials); no request is made and no Firebase code loads while flagged | 7 |
| Dashboard analytics | `/dashboard` ("Demo data" badge) | Every metric and chart is a hardcoded object — no analytics endpoint | — |
| Changelog page | `/changelog` ("Demo data" badge) | Renders the original template's release notes; `GET /changelog` exists on the backend but isn't wired here | — |
| Billing tab | Settings › Billing (notice replaces the panel) | `GET /account/billing` returns fixed stub values — no billing system | — |
| Profile photo / user avatars | Profile tab, user create/edit forms (disabled + badge) | Uploads succeed but stored image URLs 404 — the Local storage provider doesn't serve files yet | 1 (serve fix) / 4 (R2) |
| Server theme sync | — (no UI; calls suppressed) | `GET/PUT /settings/theme` doesn't exist — theme stays local | — |
| Role's current permissions | Roles › Assign permissions (dialog opens empty with a badge) | `GET /api/v1/roles/{id}/permissions` doesn't exist, so the dialog cannot pre-check what the role already has; saving replaces the whole set | — |
| Phone confirmation by SMS | Profile tab, phone numbers (Confirm hidden, badge) | Offered only while `GET /me/policy` reports `phoneVerification` (SMS service active); a real Twilio round trip was never run | 6 |
| Role deletion | Roles table (disabled + badge) | `DELETE /api/v1/roles/{id}` doesn't exist — the button would 404 | — |

## Using this starter in your project

1. **Rename the app** — `<title>` in `index.html`, the logo files in `public/img/logo/`, and `"name"` in `package.json`.
2. **Point it at your API** — set `VITE_API_BASE_URL` in `.env` (default falls back to `/api`), and update the dev proxy `target` in `vite.config.ts` (two places, both currently `https://localhost:7125`).
3. **Sign in** with the seeded admin `admin@example.com` / `Admin@1234` and complete the forced email + password change — every other request is rejected until you do.
4. **Switch features on** in `src/configs/features.config.ts` as your backend phases land or providers get configured — one flag per feature, no env vars.
5. **Keep `src/kit/` and `src/core/` untouched** — they're the shared foundation; fixes go upstream into this starter, not into your copy.
6. **Pull later starter updates** by keeping this repo as a git remote and merging/cherry-picking from its `stage` branch. The less you touch `kit/`/`core`, the cheaper that merge stays.

### One repository or two

`dotnet-backend-starter` and `react-admin-starter` stay separate and are the **source of truth**. Choose the layout for each new project, and inherit from the `stage` branch.

This section takes precedence over any step that suggests copying the code without its Git history.

| Choose | When |
|---|---|
| One repository | Same team, changes usually touch both sides, released together |
| Two repositories | Separate teams, access or release schedules, or one side is reused alone |

#### One repository (`backend/` + `frontend/`)

Create it with `git subtree`:

```bash
git init -b main my-project
cd my-project
git commit --allow-empty -m "chore: initial commit"
git subtree add --prefix=backend https://github.com/yasserbraidy/dotnet-backend-starter.git stage --squash
git subtree add --prefix=frontend https://github.com/yasserbraidy/react-admin-starter.git stage --squash
git remote add origin <your-repo-url>
git push -u origin main
git switch -c stage
git push -u origin stage
git switch -c development
git push -u origin development
```

Then adjust the new project:

- Move the workflows to the root `.github/workflows/`, give them unique names, and add `paths:` filters and working directories. GitHub ignores workflows in subfolders.
- Update deployment paths (Docker context, copied files, `strip_components`).
- `run-starter.bat` expects two sibling folders with the starter names. Point it at `backend/` and `frontend/`.
- Add a short root `CLAUDE.md` that points to `backend/CLAUDE.md` and `frontend/CLAUDE.md`. Keep each folder's `.gitignore` and `.claude/`.
- The two apps still run and deploy separately. Serving React from the .NET app (`wwwroot`) is **not built into the starters yet**.

Take starter updates (clean working tree; pull only the side that changed):

```bash
git switch development
git switch -c chore/starter-update
git subtree pull --prefix=backend https://github.com/yasserbraidy/dotnet-backend-starter.git stage --squash
git subtree pull --prefix=frontend https://github.com/yasserbraidy/react-admin-starter.git stage --squash
```

Merge that pull request with a **merge commit**. Squash or rebase merging can break later subtree pulls.

#### Two repositories

Clone each starter and keep it as the `upstream` remote. Do not use "Use this template", a ZIP download or a fresh `git init`: they drop the shared history. For this repository (repeat in the other starter):

```bash
git clone https://github.com/yasserbraidy/react-admin-starter.git my-project-frontend
cd my-project-frontend
git remote rename origin upstream
git remote set-url --push upstream DISABLED
git remote add origin <your-repo-url>
git switch --no-track -C main upstream/stage
git push -u origin main
git switch -c stage
git push -u origin stage
git switch -c development
git push -u origin development
```

Take starter updates:

```bash
git switch development
git switch -c chore/starter-update
git fetch upstream
git merge upstream/stage
```

#### After every update

- Resolve conflicts, keeping the project's own behaviour, then build and test.
- If the backend contract changed, run the `api-client-sync` skill.

#### Sending a fix back to the starter

Put each shared fix in its **own commit**, titled `fix(starter): ...`, with no project-specific code. In the starter, create a branch from `development`, then:

- **From a one-repository project**, export the commit in the project and apply it in the starter:

  ```bash
  # in the project root
  git format-patch -1 <sha> --relative=frontend -o ../starter-patches
  # in the starter
  git am -3 <path-to-the-patch-file>
  ```

- **From a two-repository project**, in the starter:

  ```bash
  git fetch <project-repo-url> development
  git cherry-pick <sha>
  ```

Open a pull request into `development`. Projects receive the fix after it reaches `stage`. Do not use `git subtree push`, and never merge a project branch into a starter: both can carry project code with them.

## Stack

- React 19, TypeScript, Vite
- Tailwind CSS v4, React Router v7
- Zustand (state), React Hook Form + Zod (forms)
- @microsoft/signalr ^10.0.0 (real-time notifications)
- ApexCharts, react-csv
- openapi-typescript ^7.13.0 (dev only: generated gym API types)

## Setup

```
npm install
npm run dev       # dev server at http://localhost:5273 (proxies /api → https://localhost:7125)
npm run build     # production build (vite build, output: build/)
npm run prettier  # format check (CI runs it)
npm run lint      # ESLint
npm run format    # Prettier fix + ESLint fix
npm run typecheck # tsc --noEmit (vite build does not type-check; CI runs it)
npm run generate:api  # regenerate the gym API types (see "Generated gym API client")
```

No test suite exists.

### Web push (optional, Firebase)

Browser push registration is built but stays behind the `pushDevices` flag in `src/configs/features.config.ts` and the `notificationPush` policy capability. With either off, no Firebase code is downloaded and no request is made. To use it, create a Firebase web app and set these at BUILD time (environment variables or `.env`; `.env.example` lists them, never commit real values). In development the team's values come from Infisical (root README, "Secrets from Infisical"). The Docker image does not pass them to the client build yet (root README, same section).

| Variable | Needed | Meaning |
| --- | --- | --- |
| `VITE_FIREBASE_API_KEY`, `VITE_FIREBASE_PROJECT_ID`, `VITE_FIREBASE_MESSAGING_SENDER_ID`, `VITE_FIREBASE_APP_ID` | yes | Web-app config from the Firebase console. Public values, not secrets. |
| `VITE_FIREBASE_AUTH_DOMAIN`, `VITE_FIREBASE_STORAGE_BUCKET` | no | Passed through to `initializeApp`. |
| `VITE_FIREBASE_VAPID_KEY` | recommended | Web Push certificate public key (Cloud Messaging). |

The Firebase SDK is its own lazy chunk (`firebase/app` and `firebase/messaging`, loaded by `src/infrastructure/push/webPush.ts`). The service worker `public/firebase-messaging-sw.js` is served from the site root and needs no configuration: it does not load the SDK, it only shows the payload FCM delivers and opens the app on click, so there is no config to pass through a query string. The backend must also have a real `firebase-push` integration and `Push:Provider=Firebase`. None of this has been run against a real Firebase project.

### Generated gym API client

The gym modules (OpenAPI tags M1 to M11) are typed from the backend's OpenAPI document; the starter routes (tag
Platform) keep their hand-written API files.

| What | Where |
| --- | --- |
| OpenAPI snapshot (committed) | `openapi/v1.json` |
| Generator script | `scripts/generate-api.mjs` (`npm run generate:api`, uses `openapi-typescript`, dev only) |
| Generated types (committed, never edited by hand) | `src/infrastructure/api/generated/gym.ts` |
| Typed request helper, date helpers | `src/infrastructure/api/gym/call.ts`, `src/infrastructure/api/gym/dates.ts` |
| Thin API files, one per domain | `src/infrastructure/api/gym/<domain>Api.ts` (`api<Verb><Resource>`) |

```
npm run generate:api                                                  # from the committed snapshot
npm run generate:api -- --from http://localhost:5121/openapi/v1.json  # refresh the snapshot from a local API first
npm run generate:api -- --from ../Core.Mobile/openapi/v1.json         # or from a file
```

The script keeps only the gym operations and the schemas they use, deletes `src/infrastructure/api/generated/`, writes
it again and formats it with Prettier; a second run gives no diff. CI regenerates and fails when the committed output
differs from the snapshot. To refresh from a local API, run it in Development (`dotnet run --project Core.Api`;
`/openapi/v1.json` is on in Development and Staging, stubs are on in Development) and use the http port 5121: Node's
`fetch` refuses the self-signed dev certificate on 7125.

The Flutter app keeps its own copy, `Core.Mobile/openapi/v1.json`, so a client-only change never starts the mobile
workflow. Both come from the same `/openapi/v1.json`: when the contract changes, refresh both (`--from` here,
`tool/generate_api.sh --from` there) and regenerate both clients.

`call(method, path, options)` takes a path as the spec spells it (`'/api/v1/challenges/{id}'`); `params`, `query`,
`headers` and `body` are typed from that operation, the request goes through `apiClient`, and the envelope `payload`
comes back typed. Errors are the usual typed errors from `@/core`; a 501 (`Stub.Disabled`, a contract stub with
`Stubs:Enabled` off) is a `NotImplementedError`. Timestamps (`ddMMyyyy HH:mm:ss`, UTC), gym dates (`ddMMyyyy`) and gym
times (`HH:mm`) stay strings in the types; `dates.ts` converts them at the edge, and gym-local dates and times never
become a `Date`.

Features import the thin API files and the types they export, never `generated/` (ESLint refuses it outside
`src/infrastructure/api/`); `any` is an error everywhere in `src/infrastructure/api/`.

## Architecture

```
src/
  @types/         — shared TypeScript types (auth, theme, navigation, routes, common)
  auth/           — AuthContext, AuthProvider, useAuth hook (drives the forced credential rotation)
  components/     — app-level shared components (ComingSoon, FeatureGuard, FeatureSwitches, GoogleSignIn, InfoTip, PeriodSelect, PushForeground, SupportSessionBanner, ledger)
  configs/        — app.config, endpoint.config, features.config, firebase.config, routes.config
  core/           — ApiClient/ApiResponse/TokenProvider interfaces + re-exports (do not modify)
  infrastructure/ — HTTP client (ApiClient, ApiProvider, HandleResponse), AuthService, API functions, gym API client (api/gym/ over the generated types in api/generated/), push/ (lazy Firebase web push)
  domain/         — business interfaces, base entities, constants
  features/       — one folder per page/feature (see anatomy below)
  hooks/          — shared hooks (useNotificationHub, useJobRunStream, useMePolicy, useAppSettings, useNavigationTree, useIsPhone, scopeGuards)
  routing/        — route guards and AllRoutes
  store/          — Zustand stores
  utils/          — shared utility functions
  kit/            — UI component library (do not modify)
```

## Feature anatomy

Every feature follows the same structure — page shell + hook + interfaces + presentational sections:

```
src/features/[Name]/
  index.tsx              — page shell: composes sections, passes hook state as props, no logic
  hooks/index.ts         — single hook returning a typed State interface (all state + actions)
  interfaces/index.ts    — State interface, section props, form value types
  sections/[Name]/       — UI blocks that receive props only, no direct API calls
```

All HTTP goes through `apiClient` from `@/core` (wrapped in `handleResponse<ApiResponse<T>>`); API functions live in `src/infrastructure/api/`; endpoint paths live in `src/configs/endpoint.config.ts`, except the gym paths, which come from the generated `paths` type (see "Generated gym API client").

## Adding a Feature

1. Create `src/features/[Name]/index.tsx`
2. Create `src/features/[Name]/hooks/index.ts`
3. Create `src/features/[Name]/interfaces/index.ts`
4. Add to `protectedRoutes` in `src/configs/routes.config/routes.config.ts`
5. Add nav entry in `src/configs/navigation.config.ts` (app-owned; `src/kit/configs/navigation.config` is a re-export shim — do not add entries there)
6. Add icon in `src/configs/navigation-icon.config.tsx` (the kit file re-exports it)

If the feature's backend doesn't exist yet: add it to `src/configs/features.config.ts` as `comingSoon` and gate its controls — never ship a button that 404s.
