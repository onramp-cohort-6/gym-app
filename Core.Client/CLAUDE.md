# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Goal

React admin starter, now fully wired to a real backend (no mock layer). `src/features/` contains a complete reference app — auth, users, roles, permissions, workspaces (Super Admin's all-workspaces console, formerly "tenants" — see `src/features/workspace-switcher/` for the everyday per-user switcher), admin/account activity logs, account settings, real-time notifications, dashboard — all following the same feature anatomy. Use these as the pattern when adding new features.

## Inheriting this starter into a new project

The two starters (`dotnet-backend-starter`, `react-admin-starter`) stay separate and are the source of truth. The owner chooses one or two repositories per project — ask if it was not stated. Inherit from `stage`. Full commands: README → "One repository or two". This section takes precedence over older notes about how to copy the starter or where to take updates from.

- **One repository:** `git subtree add --squash` the starters into `backend/` and `frontend/`. Move workflows to the root `.github/workflows/` (unique names, path filters, working directories), fix deployment paths and `run-starter.bat`, and add a root `CLAUDE.md`. Updates: `git subtree pull --squash` on a `chore/starter-update` branch, merged with a merge commit (never squash or rebase). The apps still run separately: serving React from .NET is not built into the starters yet.
- **Two repositories:** clone each starter (keep the history), rename its remote to `upstream`, disable pushing to it, and add the project's own `origin`. Updates: `git fetch upstream`, then `git merge upstream/stage` on a `chore/starter-update` branch.
- **After every update:** resolve conflicts keeping project behaviour, then build and test. If the backend contract changed, run the `api-client-sync` skill.
- **Fixes back to the starter:** one isolated `fix(starter):` commit without project code. One-repository project: `git format-patch -1 <sha> --relative=frontend`, then `git am -3` in the starter. Two repositories: fetch the project and `git cherry-pick`. Open a pull request into the starter's `development`; projects receive it once it reaches `stage`. Never use `git subtree push` or merge a project branch into a starter.

## Commands

| Command          | Purpose                                                                                                     |
| ---------------- | ----------------------------------------------------------------------------------------------------------- |
| `npm run dev`    | Dev server at http://localhost:5273 (proxies `/api` → `https://localhost:7125`, self-signed local dev cert) |
| `npm run build`  | Production build (output: `build/`)                                                                         |
| `npm run prettier` | Prettier format check (CI runs it; `npm run prettier:fix` writes)                                         |
| `npm run lint`   | ESLint                                                                                                      |
| `npm run format` | Prettier fix + ESLint fix                                                                                   |
| `npm run typecheck` | `tsc --noEmit` (`vite build` does not type-check; CI runs it)                                           |
| `npm run generate:api` | Regenerate the gym API types from `openapi/v1.json` (`-- --from <url\|file>` refreshes the snapshot first) |

There is no general test suite. `npm run test:feature-guard` (needs a local Chrome) checks the feature-off redirect.

## Path Alias

`@/` maps to `src/`. Use it everywhere — no relative `../` imports across feature boundaries.

## Architecture Overview

```
src/
  @types/          — shared TypeScript types (auth, theme, navigation, routes, common)
  auth/            — AuthContext, AuthProvider, useAuth hook (wraps signIn/signOut; also
                     drives the seeded-admin forced credential rotation — sessions whose
                     access token carries `must_change_credentials` are routed to
                     /force-change-credentials and the API rejects everything else) +
                     sessionLifecycle — the onSessionLifecycleEvent registry that drops
                     user/workspace-scoped caches at sign-in/sign-out/workspace-change
                     (listeners are not awaited — resets must be synchronous)
  components/      — app-level shared components (ComingSoon, FeatureGuard, FeatureSwitches, GoogleSignIn, InfoTip, PeriodSelect, SupportSessionBanner, ledger)
  configs/         — app.config, endpoint.config, features.config, firebase.config,
                     routes.config, navigation.config + navigation-icon.config (the
                     app-owned nav tree and icon map — the kit files only re-export them)
  core/            — ApiClient/ApiResponse/TokenProvider interfaces + re-exports (do not modify)
  infrastructure/  — HTTP client (ApiClient, ApiProvider, BaseService, HandleResponse), AuthService, API functions, gym API client (api/gym/ over the generated types in api/generated/)
  domain/          — business interfaces (IUser, IRole, etc.), base entities, constants
  features/        — all app pages
  hooks/           — shared hooks (useNotificationHub, useJobRunStream, useMePolicy, useAppSettings, useNavigationTree, useIsPhone, scopeGuards)
  routing/         — AllRoutes, guards (ProtectedRoute, PublicRoute, AuthorityGuard)
  store/           — Zustand stores: authStore, themeStore, localeStore, routeKeyStore, notificationStore
  utils/           — shared utility functions
  kit/             — UI component library (never modify)
```

`src/domain/mock/` has been removed (it was dead code from an earlier mock-API phase). Don't reintroduce mocking; the app runs against the real backend exclusively (see Data Layer below).

## Feature Anatomy

Every feature follows this exact structure:

```
src/features/[Name]/
  index.tsx              — page shell: composes sections, passes hook state as props, no logic
  hooks/index.ts         — single hook returning a typed State interface (all state + actions)
  interfaces/index.ts    — State interface, all section props interfaces, form value types
  sections/[Name]/       — UI blocks that receive props only, no direct API calls
```

The hook in `hooks/index.ts` owns all `useState`, API calls, and business logic. It returns a single object typed against the `State` interface in `interfaces/index.ts`. Sections are purely presentational.

Multi-page domains nest this same anatomy per sub-page instead of flattening it:

- List/CRUD domains (`users`) keep the list page at the feature root and put `create/`, `edit/`, `details/` as sibling folders, each with its own `index.tsx` + `hooks/` + `interfaces/`. `src/features/users/form/` is a shared folder (`UserForm.tsx`, `UserCreateForm.tsx`, and section files) imported by both `users/create/` and `users/edit/`, not a page in its own right.
- Grouped domains (`account/settings`, `account/activity-log`, `account/roles-permissions`, `dashboard/home`, `notifications/compose`, `notifications/sent`) put each sub-page in its own folder under the parent, same rules apply. `account/roles-permissions` deviates from the standard anatomy: `constants.ts`/`types.ts` at the feature root instead of `interfaces/index.ts`, multiple named hook files (`useRolePermissionsRoles.ts`, `useRolePermissionsUsers.ts`) instead of a single `hooks/index.ts`, plus an extra `store/rolePermissionsStore.ts` (local Zustand store).

## HTTP / API Layer

All API calls flow through `apiClient` from `@/core`:

```ts
import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'

const raw = await apiClient.get<IFoo[]>(endpointConfig.foos)
return handleResponse<ApiResponse<IFoo[]>>(raw)
// returns ServiceResult<ApiResponse<IFoo[]>> — access data via .data
```

`handleResponse` throws typed errors on non-2xx: `BadRequestError`, `UnauthorizedError`, `ForbiddenError`, `NotFoundError`, `ConflictError`, `UnprocessableEntityError`, `TooManyRequestsError`, `ServerError` — all importable from `@/core`.

API functions live in `src/infrastructure/api/` only. One file per domain (e.g. `userApi.ts`, `roleApi.ts`). Export DTOs and async functions named `api[Verb][Resource]`.

Endpoints are defined in `src/configs/endpoint.config.ts`. Gym routes (OpenAPI tags M1 to M11) are the exception: their paths come from the generated `paths` type and go through `call()` (see "Generated gym API client (S0.4)").

## Data Layer

There is no mock layer — `enableMock` in `src/configs/app.config.ts` is `false` and `MockApiClient` has been removed. All features call the real backend through the `Api` client pointing to `VITE_API_BASE_URL` (falls back to `/api`, proxied to `https://localhost:7125` in dev, self-signed local dev cert). Set `VITE_API_BASE_URL` in `.env` for a non-default backend, otherwise rely on the Vite proxy.

The changelog page still shows static demo data instead of calling the backend, with a visible "Demo data" badge (`src/features/changelog/index.tsx` renders a hardcoded array — `GET /api/v1/changelog` exists on the backend but isn't wired here yet). `GET /account/billing` is the inverse: it answers, but with fixed stub values, so the Billing settings tab renders a coming-soon notice instead. The full list lives in `features.config.ts` (below) and the README's coming-soon table.

## Languages and direction

English and Arabic. `src/configs/languages.config.ts` lists them with their direction; `src/store/localeStore.ts` applies the choice (i18next, dayjs, `<html lang>`, and the theme direction) on change and after a reload. Arabic dates use `dayjs/locale/ar-sa` registered as `ar`, so digits stay Western as in the mobile app. The choice is offered in account settings and by `components/LanguageSwitch` on the sign-in and no-access screens. Outside `src/kit`, use logical classes (`ms-`, `me-`, `ps-`, `pe-`, `text-start`, `text-end`), not left and right ones. Many screens still have hard-coded English. `es.json` and `zh.json` exist but are not registered.

## Feature Flags — "Coming soon"

`src/configs/features.config.ts` is the single switchboard for features that exist in the UI but aren't usable yet — backend endpoint missing, provider logging-only by default, or the view renders demo/stub data. It's a typed map `featureKey → { status: 'available' | 'comingSoon', phase?, message, devNote }`; `isFeatureAvailable(key)` and `featureFlag(key)` are the helpers. No env vars — an inheriting app flips entries to `'available'` in this file as its backend phases land.

`message` is the only text users ever see (badge tooltip, notice body). Write one short friendly sentence in plain language — _what_ + _coming soon_, plus an optional "meanwhile" hint when one exists (e.g. "Use an authenticator app for now."). Never mention endpoints, HTTP codes, config keys, phase numbers, or blame ("would 404", "left over"). `devNote` holds the technical reason for developers and `phase` the backend `Plan.md` phase — neither is ever rendered.

`src/components/ComingSoon/` provides the two kit-only primitives used to mark them:

- `ComingSoonBadge` — inline `Tag` ("Coming soon", or "Demo data" for demo views) with a `Tooltip` showing the flag's `message`. Sits beside the disabled control.
- `ComingSoonNotice` — block-level panel that replaces a whole page/section whose flow can't run at all (e.g. `/forgot-password`), so the route still answers but never fires the missing endpoint.

Rules for flagged features, enforced everywhere they appear:

- The control stays visible — disabled with the badge — so the roadmap shows in a demo. Whole dead flows get the notice instead.
- **No API call may fire for a `comingSoon` feature** — no 404s in the network log. This includes load-time calls (e.g. `useGlobalThemeSync` skips `GET/PUT /settings/theme` — that route doesn't exist; the settings hook skips `apiGetBillingSettings`).
- A new unfinished feature gets a `comingSoon` entry here at birth. **Never ship a button that 404s or a form that silently no-ops.**
- When flipping to `'available'`, verify the backend endpoint AND its provider/data are real — not just that the route answers (billing answers, but with stub values — that stays `comingSoon`).

## Real-time Notifications

`src/hooks/useNotificationHub.ts` opens a SignalR connection (`@microsoft/signalr`) to the hub at `endpointConfig.notificationsHub`, authenticated via `tokenProvider`. It pushes unread-count/new/deleted events into `useNotificationStore` (Zustand) and exposes `markRead`/`markAllRead` invocations. The `features/notifications` feature (inbox, `compose`, `sent`) and account settings both build on top of this plus `notificationApi.ts`. The compose form sends `channels` as flags (Internal 1, WhatsApp 8); its WhatsApp checkbox is shown only while `isFeatureAvailable('notificationWhatsAppChannel')` (the backend policy capability) is true, so no WhatsApp request is ever made while the service is inactive.

The signed-in header owns the one hub connection. A page that needs live data subscribes with `useRealtimeEvent(name, handler)` (`src/hooks/useRealtimeEvent.ts`) and never opens its own; the typed event names and payloads are in `src/hooks/realtimeEvents.ts` (the gym events of `docs/gym/api-contract.md` plus `notification.new` and `notification.deleted`). Events are hints: the handler re-reads through the API. The client-side event `reconnected` fires when the connection is back after a drop, or when the first connect succeeds only after a retry; events sent meanwhile are lost, so a page with live data handles it by re-reading. `src/hooks/hubReconnect.ts` holds the retry rules: the first connect and every reconnect are retried without limit (1, 2, 5, 10, then 30 s, plus up to 20%), and an expired access token is renewed through an ordinary API read before connecting. Do not call `refreshAccessToken()` there: it signs the user out on a network error.

## Jobs (platform admin)

Platform-admin console for the background job engine. `/jobs` lists the registered jobs (KPIs, period filter, trigger now with confirmation), `/jobs/:key` shows one job (schedule with a cron builder, run history, KPIs) and `/jobs/:key/runs/:runId` shows one run (live status, progress, streamed logs, log export). Files: `src/features/jobs/` (page, `JobDetail/`, `JobRunDetail/`, `hooks/jobPresentation.ts` for status/format helpers, with a neutral fallback for unknown job names), `src/infrastructure/api/jobApi.ts`, `src/hooks/useJobRunStream.ts`, shared UI in `src/components/ledger/` and `src/components/PeriodSelect/`. API: `GET /jobs[?from&to]`, `GET /jobs/{key}`, `PUT /jobs/{key}/schedule`, `POST /jobs/cron/describe`, `GET /jobs/{key}/runs`, `POST /jobs/{key}/trigger`, `GET /jobs/runs/{runId}`, `GET /jobs/runs/{runId}/logs[/export]` (all under `/api/v1`). Real-time: SignalR hub `/api/v1/hubs/jobs` (`JoinJobs`, `JoinRun`/`LeaveRun`; events `job.run.status`, `job.run.progress`, `job.run.logs`), with a 30-second safety refetch. Gate: route and nav authority `['super_admin']` (the hub and every endpoint are platform-admin only server-side).

## Email Verification Gate (S9) and Password Reset (S10)

`GET /me/policy` carries `mustVerifyEmail` (`useMePolicy`). `ProtectedRoute` and the post-login layout route such a user to `/verify-email` (after the credentials and forced-password gates); a 403 `Auth.EmailVerificationRequired` from any call fires the browser event `app:email-verification-required` (from `throwMappedApiError`) and the policy hook re-reads. `/forgot-password` and `/reset-password` use the emailed-code endpoints; the sign-in link shows only when the public `GET /settings` flag `passwordResetByEmail` is true (`useAppSettings`). The platform page switches the gate itself (`forceEmailVerificationAtSignIn`, off by default).

## Phone confirmation (Phase 6)

The phone numbers list in account settings (`sections/Profile/PhoneNumbersFields.tsx`) shows a "Confirmed" tag per number or, for an unconfirmed one, the `PhoneConfirm` control (`sections/Profile/PhoneConfirm/`, own `hooks/` + `interfaces/`: send a code, enter it, 60 s resend cooldown) via `apiSendPhoneCode`/`apiConfirmPhoneNumber`. The control is rendered only while `useMePolicy().isEnabled('phoneVerification')` is true; otherwise a `ComingSoonBadge` (`phoneConfirmation` in `features.config.ts`) is shown and no request is made. The Two-Factor section reads `hasConfirmedPhoneNumber` from `GET /account/mfa` and keeps SMS/WhatsApp Enable disabled with a hint until a number is confirmed.

## Sign-in by phone (Phase 6)

The sign-in identifier field also accepts a confirmed phone number in international form (leading `+`). `GET /settings` carries `phoneLogin` (`useAppSettings`); only while it is true does `SignInForm` word the label and show a hint (`signIn.identifierWithPhone`, `signIn.phoneHint`), and a value starting with `+` is checked against a phone shape before submit (`signIn.phoneInvalid`). It is the same `POST /auth/login` call as email and username: no new request path, the password is still required, and every failure is the same generic message.

## Two-factor authentication (Phase 8)

Account settings › Two-Factor (`features/account/settings/sections/Mfa/`: `index.tsx` + `RecoveryCodesPanel.tsx`; state in the settings hook) reads `GET /account/mfa` (`apiGetMfaStatus`, only while the tab is open and after each change) to show which methods are on. Every channel is listed; Enable is active only for channels the policy offers (`useMePolicy().mfaChannels`) and whose prerequisite exists (email address, phone number, push device token, all from the status), otherwise it stays disabled with a hint, so no call fires for an unavailable channel (this dynamic policy replaces static `comingSoon` flags for SMS/WhatsApp/Push). TOTP enrolment draws the `otpauth://` URI as a QR code (`qrcode.react`) with the key shown as a fallback; a disable needs the password or a current code and signs the user out everywhere. Recovery codes (issued on the first confirmed method, or by `enable` for Email/Push) are shown once with copy and download and then dropped from memory; the section also shows how many are left and regenerates them behind the same re-auth. The sign-in challenge (`features/auth/MfaVerify/`) lets the user choose a channel, sends a code with a cooldown, **auto-sends** when the account's only method is one delivered channel (never when TOTP is also offered), and has a recovery-code entry that always goes through the Totp channel (the backend accepts a recovery code there even when TOTP is not enabled). Strings are under `policy.mfaSetup` and `policy.mfaVerify` in `en.json` (other locales fall back to English).

## Workspace suspension (Phase 17)

The platform workspaces console (`src/features/workspaces`) lets a platform admin suspend and reactivate a
workspace (`POST /workspaces/{id}/suspend|reactivate`, `apiSuspendWorkspace`/`apiReactivateWorkspace`) through
`WorkspaceSuspensionDialog` (confirmation, optional reason). `GET /workspaces` returns `isSuspended`,
`suspendedAt`, `suspensionReason`; the table shows a "Suspended" tag (reason as tooltip) and, separately, a
"Deactivated" tag for the user-deactivation cascade (`isActive: false`). Strings are in the
`workspaceSuspension.*` locale keys. The member-facing switcher's `isWorkspaceActive` already folds suspension in.

## Workspace branding (Phase 11)

The manage-workspace drawer (`features/account/settings/sections/Workspaces/`) has a `Branding` section (own `hooks/` + `interfaces/`): logo upload/remove, display name, time zone (`Intl.supportedValuesOf`) and currency, via `apiGetMyWorkspaceSettings`, `apiUpdateMyWorkspaceSettings`, `apiUploadMyWorkspaceLogo`, `apiDeleteMyWorkspaceLogo` (`/workspaces/mine/settings|logo`). Those endpoints act on the session workspace, so the section is editable only when the managed workspace is the current one; otherwise it asks the admin to switch first and fires no request. `GET /auth/my-workspaces` carries `displayName`, `logoUrl`, `timeZone`, `currency`: the My Workspaces list and the header workspace switcher show the logo and the display name (falling back to the name). Strings are under `workspaceBranding.*` in all four locales.

## Google sign-in (Phase 9)

`GET /settings` carries `googleSignIn` and `googleClientId` (`useAppSettings`). `src/components/GoogleSignIn/` holds `googleIdentity.ts` (lazy loader of Google Identity Services, injected only when a button mounts), `GoogleSignInButton` and `GoogleContinue` (divider + button, renders nothing and loads no script unless `googleSignIn` is true). Sign-in and sign-up render it; the credential goes to `apiSignInWithGoogle` (`POST /auth/external/google`) through `AuthProvider.signInWithGoogle`, which shares the finish-sign-in path with password login, including the MFA challenge. Settings has a Connected accounts tab (`sections/ConnectedAccounts`, `externalLoginApi.ts`) to link and unlink; it shows the `socialLogin` coming-soon notice and fires no request while Google is off. The `socialLogin` entry in `features.config.ts` stays `comingSoon` for that reason.

## Push devices (Phase 7)

Settings has a Push devices tab (`sections/PushDevices`, `usePushDevices.tsx`, `pushDeviceApi.ts`): list the registered devices (`GET /account/push-devices`, the token is never returned, only `tokenHint`), remove one, and send a test push to own devices (`POST /account/push-devices/test`). The `pushDevices` entry in `features.config.ts` stays `comingSoon` until a real Firebase send has been verified, so the tab shows the notice and fires NO request while flagged; once it is `available` the tab also needs `useMePolicy().isEnabled('notificationPush')`, otherwise it shows a short "not switched on" note and still makes no request. The same two gates guard `components/PushForeground`, mounted in the signed-in layout (`features/auth/layouts/Layouts.tsx`), which does nothing unless both pass.

Browser registration (built, never run against a real Firebase project): `src/infrastructure/push/webPush.ts` holds all of it. `firebase/app` and `firebase/messaging` are only ever loaded with dynamic `import()` inside its functions (a separate build chunk, never in the entry bundle; do not add a static `firebase` import anywhere). Config comes from `src/configs/firebase.config.ts` (`VITE_FIREBASE_*`, see the README; `isFirebaseConfigured()` is false without the four required values). Flow: the user clicks "Enable on this browser" (the ONLY place `Notification.requestPermission()` runs, never on load), then the service worker `public/firebase-messaging-sw.js` is registered at Firebase's default scope, `getToken` runs, and `POST /account/push-devices` is called with platform `web` and a name from the user agent. A `{ userId, deviceId }` marker in `localStorage` tells the tab which listed device is this browser. "Turn off on this browser" (or Remove on that device) deletes the server entry first, then `deleteToken` and unregisters the worker. Unsupported browsers, a build without Firebase config and a denied permission each show a clear message (`pushRegistration.status.*`, all four locales) and make no request. Foreground messages (page open) show as a toast; the worker shows the notification when no page is visible. The worker deliberately does not load the Firebase SDK, so it needs no config (no query string or postMessage) and no third-party script; it reads FCM's `{ notification: { title, body } }` payload itself. Not verified: a real token, a real delivery, iOS Safari (needs an installed web app) and the worker's payload handling against a live FCM message. The client CSP (`nginx/security-headers.inc`, `SpaHosting`) sets no `default-src`, `script-src` or `connect-src`, so Firebase needs no change there; if those directives are ever added, allow the Firebase endpoints (`*.googleapis.com`) for `connect-src`; no gstatic script is needed because the worker has no `importScripts`.

## Feature Registry (feature switches)

`GET /me/policy` returns `features`: the registry keys that are on for the signed-in user in the session organisation (platform, organisation and membership switches combined by the backend). `useMePolicy` exposes `features` and `isFeatureEnabled(key)`; keys are listed in `src/configs/featureKeys.ts` (`FEATURE_KEYS`). This is separate from the "coming soon" flags in `features.config.ts`.

- **Routes**: wrap a protected route in `lazyFeature(FEATURE_KEYS.x, () => import(...))` (`src/components/FeatureGuard/`); a hidden feature redirects to `/access-denied` and nothing renders while the policy loads.
- **Navigation**: `useNavigationTree` filters the nav tree by `NAVIGATION_FEATURES` (nav key to feature key) and drops empty groups; the four kit nav templates read it.
- **Sign-up**: the website has none (M1.20-D): `/sign-up` redirects to `/sign-in`, which tells members to get the app and gym owners to contact us (`configs/contact.config.ts`). The backend `signUp` switch stays on for the mobile app; the web does not read `signUpOpen`. Create gym (`/workspaces/new`, switcher, account settings) shows only to the platform admin while `workspaceCreation` is on.
- **No installation mode**: there is no Single/Multi concept any more; everything is a feature switch. Public sign-up is the `signUp` switch (backend only: the website has no sign-up, M1.20-D), self-service organisation creation is `workspaceCreation`, adding people directly is `usersForceAdd`, invites are `inviteByEmail`.
- **Workspace switcher**: the list to switch between needs the `workspaceSwitcher` key and more than one organisation; "Add or invite" (`inviteByEmail`) and "Create new workspace" (`workspaceCreation`) follow their own keys, so they stay reachable with one organisation.
- **Invite management**: the manage-workspace drawer (`features/account/settings/sections/Workspaces/`) shows a `PendingInvites` section (own `hooks/` + `interfaces/`) when `inviteByEmail` is available: open invites with Pending/Expired status and expiry, resend, and revoke behind a confirm dialog (`apiGetWorkspaceInvites`, `apiResendWorkspaceInvite`, `apiRevokeWorkspaceInvite`; strings under `policy.invites` in `en.json`, the other locales fall back to English).
- **Webhooks (Phase 14)**: the manage-workspace drawer also shows a `Webhooks` section (`.../Workspaces/Webhooks/`: `index.tsx`, `hooks/index.tsx`, `hooks/useWebhookDeliveryLog.tsx`, `interfaces/`, `WebhookFormDialog`, `WebhookSecretDialog`, `WebhookDeliveryLog`) for workspace admins: create (the signing secret is shown once in `WebhookSecretDialog`, never fetched again), edit, enable/disable, send a test event, rotate the secret, delete, and a paged delivery log with attempts and payload. API in `src/infrastructure/api/webhookApi.ts` (`apiGetWebhooks`, `apiCreateWebhook`, `apiUpdateWebhook`, `apiDeleteWebhook`, `apiRotateWebhookSecret`, `apiSendWebhookTest`, `apiGetWebhookDeliveries`, `apiGetWebhookDelivery`, `apiGetWebhookEventTypes`); strings under `policy.webhooks` in `en.json` (other locales fall back to English). No feature key: the backend gates it by workspace admin.
- **API keys** (Phase 13): the manage-workspace drawer shows an `ApiKeys` section (own `hooks/` + `interfaces/`) when `apiKeys` is on and the drawer is for the SESSION workspace (the endpoints say `/workspaces/mine/api-keys`): list with status/last used/expiry, create dialog (name, read-only scopes, expiry) that reveals the plaintext key once with a copy button and drops it from memory on close, revoke behind a confirm dialog (`apiKeyApi.ts`; strings under `policy.apiKeys` in `en.json`, other locales fall back to English).
- **Admin screens** (`src/components/FeatureSwitches/`): the platform page lists every feature with a platform switch; the workspaces console has an organisation features drawer; the member drawers have a per-member features drawer (organisation admin or platform admin).
- **Setup wizard**: `/setup` (platform admin) runs while `/me/policy` reports `setupRequired`; `ProtectedRoute` routes there until `POST /platform/setup/complete`.

## Paged lists and bulk delete

The workspaces, roles, workspace members, open invites, assignable roles and API keys endpoints are paged on the server (`page`, `pageSize` up to 100, `search` on workspaces, roles and members) and answer `{ items, page, pageSize, totalCount, totalPages }`. `src/infrastructure/api/utils/paging.ts` holds the envelope type and `fetchAllPages` (reads every page through bounded requests; used by pickers and by `apiGetWorkspaces`/`apiGetRoles`, which still return whole lists). Lists a person scrolls (members drawers, pending invites, API keys, the workspaces console) use `src/hooks/usePagedList.ts` with `PagedFooter` and `PagedSearch` from `src/components/PagedFooter/`; the footer renders nothing while everything fits one page. In the workspaces console a column sort reorders the current page only. The users list deletes the selection with `apiBulkDeleteUsers` (`POST /users/bulk-delete`, chunks of 100, per-id results: refused users stay selected and the toast says how many failed) instead of one request per user.

## Generated gym API client (S0.4)

The gym modules (OpenAPI tags M1 to M11) are typed from the backend's OpenAPI document. `openapi/v1.json` is the committed snapshot; `npm run generate:api` (`scripts/generate-api.mjs`, `openapi-typescript`) keeps only the gym operations and their schemas, and rewrites `src/infrastructure/api/generated/gym.ts` (types only, committed, formatted with Prettier). `--from <url|file>` refreshes the snapshot first; use the API's http port (`http://localhost:5121/openapi/v1.json`). CI regenerates and fails on a diff. The starter routes (tag Platform) keep their hand-written API files and `endpoint.config.ts`; gym paths are NOT listed in `endpoint.config.ts`, the generated `paths` type is their single source.

- `src/infrastructure/api/gym/call.ts`: `call(method, path, options)` with the path as the spec spells it (`'/api/v1/challenges/{id}'`). `params`, `query`, `headers` and `body` are typed from the operation; it goes through `apiClient` and `handleResponse` and returns the typed `payload` (`void` for a bare `BaseResponse`). A 501 (`Stub.Disabled`) throws `NotImplementedError`; everything else is the usual typed error. `GymSchema<'Name'>` names a schema.
- `src/infrastructure/api/gym/dates.ts`: `parseTimestamp`/`formatTimestamp` (`ddMMyyyy HH:mm:ss`, UTC `Date`), `parseGymDate`/`formatGymDate` (`ddMMyyyy`, `{ year, month, day }`), `parseGymTime`/`formatGymTime` (`HH:mm`, `{ hour, minute }`). Gym-local dates and times never become a `Date`.
- Pages: `CursorPage<T>`/`CursorParams` and the offset page `PagedResult<T>` live in `utils/paging.ts`.
- Thin API files, one per domain: `src/infrastructure/api/gym/<domain>Api.ts`, functions `api<Verb><Resource>` that call `call()`, exporting the DTO types features need (`export type ChallengeDto = GymSchema<'ChallengeDto'>`) and query types (`GymQuery<'get', '/api/v1/payments'>`). Paged routes return `PagedResult<T>`, list routes (`{ items }`) return `T[]`. Today: `gymAdminApi.ts` (M1 staff side), `membershipApi.ts` (M2 plans and subscriptions), `servicesApi.ts` (M3 services), `sessionsApi.ts` (M3 sessions, spaces, coaches), `accountingApi.ts` (M2 dues and payments; `apiRecordPayment` takes the `Idempotency-Key`), `challengeApi.ts` (M5 staff side), `feedModerationApi.ts` (M7 moderation), `mediaApi.ts` (M7 media uploads, also for challenge covers and knowledge PDFs), `reportApi.ts` (M9 report cases), `chatModerationApi.ts` (M8 General channel), `knowledgeApi.ts` (M11 knowledge base), `assistantEscalationApi.ts` (M11 escalations). Cursor routes return `CursorPage<T>` and take `CursorParams`.

Rules: nobody edits `generated/` (regenerate instead). Features import the thin API files and their exported types only; ESLint (`no-restricted-imports`) refuses `generated/` outside `src/infrastructure/api/`, and `no-explicit-any` is pinned to error in `src/infrastructure/api/**`.

## General channel moderation (M8.7)

`/gym/general-chat` (`features/gym/general-chat/`), in the Moderation menu group; authority `moderation.manage`, feature key `gym.chat`. It finds the channel with `GET /conversations?type=General`, reads its messages (cursor page, newest first), hides one with a reason and restores it. A hidden message shows "removed by staff". No live updates yet (#118): the page has a Refresh button.

## Booking requests (M3.7)

`/gym/bookings` (permission `bookings.manage`, feature `gym.services`) lists the gym's bookings (`src/features/gym/booking-requests/`, API `infrastructure/api/gym/bookingApi.ts`), opening on `Requested`. `?sessionId=` and `?userId=` narrow the list. The contract does not list the allowed status moves, so `hooks/moves.ts` is the client's table: Requested: approve, reject. Approved: cancel, plus attended and no-show once the session has started. CancelRequested: accept (`Cancelled`) or keep (`Approved`). Attended and NoShow: switch to the other. Others: none. Align it when the backend rules land (M3.7-B). A refused move shows its error code (`hooks/errorToast.tsx`).

## Download page

`/download` (`features/download/`) is public and also opens when signed in (`PublicRoute` exempts it; its route is outside `authRoute`, so it has no sign-in frame). The APK link is `configs/download.config.ts` (object storage, never this server; its host, `downloads.yasserbr.dev`, is hard-coded there, so change it if the APK moves to another domain). WhatsApp and email come from `GET /public/contact` at run time; an empty value hides its button. No phone number or address belongs in Git.

## Adding a New Page

1. Create `src/features/[Name]/index.tsx` (page shell — composes sections, no logic)
2. Create `src/features/[Name]/hooks/index.ts` (state hook)
3. Create `src/features/[Name]/interfaces/index.ts` (State + section props types)
4. Add to `protectedRoutes` in `src/configs/routes.config/routes.config.ts`
5. Add nav entry in `src/configs/navigation.config.ts` (app-owned; `src/kit/configs/navigation.config/index.ts` is a re-export shim — do not add entries there)
6. Add icon in `src/configs/navigation-icon.config.tsx` (the kit file re-exports it)

The `authority` field on a route is `[]` for any authenticated user, or a string array of required roles.

## Rules (mandatory)

- **No Axios. No direct `fetch` in components.**
- All HTTP calls via `apiClient` from `@/core`, wrapped with `handleResponse<ApiResponse<T>>(raw)`.
- HTTP functions go in `src/infrastructure/api/` only.
- Never use `any`. Export every component's props interface from its own `interfaces/index.ts`.
- Do not restructure `src/core/` or `src/kit/`.
- Page components (`features/*/index.tsx`) must not contain state or API calls — delegate to the feature hook.
- A feature whose backend/provider isn't real gets a `comingSoon` entry in `src/configs/features.config.ts` and is gated via `ComingSoonBadge`/`ComingSoonNotice` — never ship a control that 404s or silently no-ops, and never fire an API call for a flagged feature.

## Branches and sync (owner rules, 2026-11-16)

- Branch from `development`. Only `main`, `stage` and `development` are long-lived. Never create a branch unless it is needed; merge it into `development` and delete it (local and remote) as soon as it is merged.
- Never switch or check out a branch with uncommitted changes. Commit first, then switch.
- Commit and push every change before ending a session. Several devices work on the same branches, so unpushed work is invisible to the others.
- Before deleting a branch, confirm its tip is an ancestor of `development`, and re-fetch first to catch new pushes.
- Commit explicit paths only (rule 37). Never commit secrets, `.env`, `bin/`, `obj/` or `node_modules/`.
- Do not run the full test suite while implementing; run it once, right before merging to `stage`. Build (or type-check) is allowed at any time.

## Before opening a PR to development

CI runs only lint on a PR into `development`, and the client has no test suite, so run the checks yourself.
Always, in this order, and paste a short result of each in the PR body:

1. `npm run prettier`, `npm run lint`, `npm run build`: all must be clean.
2. The `arch-audit` skill on the changed files.
3. The `security-audit` skill when the PR touches auth, token storage, routing guards, the API layer or the nginx headers.
4. The `api-client-sync` skill when the backend contract changed.
5. The `docs-sync` skill when a feature, endpoint, config key or package changed.

Fix a blocker before opening the PR. List non-blocking findings under "Known issues" in the PR body.

## Gym pages (staff dashboard)

Gym pages live under `src/features/gym/<page>/` with the usual anatomy, and sit in the "Gym" menu group. Their routes and menu entries are gated by the permission string (`PERMISSION` in `domain/constants/permissions.constant.ts`). They call the typed gym client (`infrastructure/api/gym/`); a route that is still a server stub throws `NotImplementedError` outside development, and the page shows "not available yet" for it. Strings are under `gym.*` in `en.json` (other locales fall back to English).

- **Check-in QR** (`/gym/check-in-qr`, `checkin.manage`): the printable QR (the print sheet is portalled beside the app root and is the only thing printed; it carries no join code), replacing the QR, and the join code with "New code" (the server allows gym admins only).
- **AI usage** (`/gym/ai-usage`, `dashboard.access`; the API itself is gym-admin only): tokens, requests and cost per day and feature for a date range, with totals summed from the rows. `GET /ai-usage` is in the contract but not in the OpenAPI snapshot, so `api/gym/aiUsageApi.ts` is hand-typed. The `aiUsage` entry in `features.config.ts` is `comingSoon`: the page shows sample rows with a "Demo data" badge and makes no request until it is flipped to `available`.
- **Check-in log** (`/gym/check-ins`, `checkin.manage`, `gym.checkIn` feature): list-page pattern with no search box (`searchable={false}`), filtered by a required date range, method and status. "Log a correction" is the create action: member lookup, day and a required reason (max 200); the row shows method "Staff correction" with who and why. Dates stay `ddMMyyyy` strings end to end (`check-in-log/dates.ts`); the default range counts from the browser's calendar.
- **Shop** (`gym.shop` feature): Products and Categories (`shop.manage`) on the list-page pattern. Products take no search (`searchable={false}`, filtered by category); categories arrive all at once and are searched in the browser. Photos go through `utils/uploadGymImage.ts`.
- **Reservations** (`/gym/shop/reservations`, `shop.fulfil`): the queue opens on Reserved; Fulfil and Cancel ask first.
- **Points** (`gym.checkIn` feature): Point rules (`points.rules.manage`) with the double-points windows; Adjust points (`points.adjust`) finds a member through the lookup route and sends an `Idempotency-Key`. The lookup needs `users.read`, `checkin.manage` or `payments.record`, so a role with only `points.adjust` sees a "cannot look this up" message.
- **Challenges** (`/gym/challenges`, `challenges.manage`, feature `gym.challenges`): create, edit, publish and delete drafts on `components/ListPage`; all challenges arrive at once and are searched in the browser. The form reads the full challenge first and locks its dates and rewards once it is published. Ranked by check-ins only. The standings drawer is cursor-paged.
- **Gym settings** (`/gym/settings`, `users.manage`): `GET/PUT /gyms/mine/settings` (contact, check-in location and radius 25 to 1000 m, join approval, cancel window, partner request days) plus the workspace `Branding` section for name, logo, time zone (required here) and currency. The server allows gym admins only: the menu entry shows only to them and to platform admins (`useIsGymAdmin`), and anyone else who opens the URL sees a short note. The daily point cap is fixed in V1 and opening hours belong to spaces, so neither is on the page.
- **Directory listing** (`/gym/directory`, `users.manage`, gym admin only like Gym settings; `features/gym/directory-listing/`, API `api/gym/directoryApi.ts`): the listing switch, public profile, opening hours, amenities and a preview of the public fields (`GET/PUT /gyms/mine/listing`, lists from `GET /directory/options`). Name and logo use the workspace `Branding` section; the phone is changed in Gym settings.
- **Join requests** (the Pending tab of `/gym/members`, `checkin.manage`): the people waiting to join, with approve and reject (optional reason, max 200, sent to the person and not stored), and the rejected ones. Front desk has no `users.read`, so it sees only this tab. Staff can block the person from a Pending or Rejected row (not told; their waiting request is rejected), and the status filter's `Blocked` choice lists blocked people with Unblock (`/gyms/mine/blocks`). Removing a member waits for its route (M1.17-B).
- **Members** (`/gym/members` and `/gym/members/:userId`, `users.read`): the gym's members built on `components/ListPage` (search, membership and role filters, read only), and one member with points, level, last visit, subscription and open dues (those two cards only while `gym.accounting` is on; it is off by default until V2). `features/gym/members/format.ts` shows timestamps in the viewer's zone, gym dates as they are, and money with the gym's currency. For a member who left, staff with `users.manage` choose "Hide content" or "Keep content" (`PUT /gyms/mine/members/{userId}/content-hidden`, confirmed first); no route returns the current value, so only the answer of the last save is shown.
- **Knowledge base** (`/gym/knowledge`, `knowledge.manage`, feature `gym.ai.assistant`): the documents the gym assistant answers from, on `components/ListPage` (title search, status filter, add, edit, delete, index again), and a test search that lists the ranked passages. The edit drawer reads the full document first, because a list row has no text. While a listed document is `Indexing`, `useIndexingWatch` asks for its status every 15 seconds. A PDF (up to 10 MB, never resized) is added from the same form: `hooks/uploadPdf.ts` uploads it as media kind `Document` and waits for `Ready` before the document is created.
- **Feed moderation** (`/gym/feed-moderation`, `moderation.manage`, feature `gym.social`): posts, reels, stories and comments on `components/ListPage` with type and status filters. Hide asks for a reason; restore does not. The server treats reels and stories as posts, so only comments use their own routes.
- **Membership plans** (`/gym/membership-plans`, `memberships.manage`, feature `gym.accounting`): create, edit and archive on `components/ListPage`; the plans arrive all at once and are searched in the browser. Archiving asks first and there is no way back in the contract. Money uses `features/gym/shared/useGymCurrency`.
- **Subscriptions** (`/gym/subscriptions`, `memberships.manage`, feature `gym.accounting`): members' subscriptions on `components/ListPage` with a status filter and no search box. "Assign plan" is the create action (member lookup, active plans only, start date, optional discount); freeze, unfreeze, cancel and renew ask first, and a 409 or 404 reloads the list. The lookup needs `users.read`, `checkin.manage` or `payments.record`, so a role with only `memberships.manage` sees a "cannot look up members" message.
- **Escalations** (`/gym/escalations`, `knowledge.manage`, feature `gym.ai.assistant`): the questions the assistant handed to staff, on `components/ListPage` (status filter, starts on Open; no search, the route takes none). The drawer shows the recent messages with their citations. An open escalation has a reply box prefilled with `draftReply`, sent only by the Answer button, and a two-step close with an optional reason; answered and closed ones are read only. `Escalation.NotOpen` reloads the escalation and `Escalation.NotFound` closes the drawer.
- **Comeback** (`/comeback`, `notifications.manage`, feature `gym.comeback`, outside the Gym menu group): the members who stopped coming, and the rules that find them. Only pending cases can be selected (up to 500, kept across pages); approving asks first, says about what share gets no message and takes an optional message that replaces the rule text. Strings are under `comeback.*` in `en.json` and `ar.json`.
- **Comeback results** (`/comeback/results`, same gate): the members who got the message against those held out (total, returned, still tracking, return rate), filtered by rule and approval date.
- **Dashboard** (`/dashboard`, the landing page, `features/dashboard/home/`): tiles from `GET /gyms/mine/dashboard`. A tile is hidden while the feature its number comes from is off. The numbers are read again when the window gets the focus. Strings are in `en.json` and `ar.json`.
- **Staff roles**: an entry shows only to roles that can use its page. Users needs `users.read` and Roles & Permissions needs `roles.manage`, so a coach sees Dashboard, Availability and Notifications. `GYM_ADMIN_ENTRIES` (`useNavigationTree`) lists the pages the server opens to gym admins only. Staff are invited and given gym roles in the manage-workspace drawer (account settings, Workspaces).
