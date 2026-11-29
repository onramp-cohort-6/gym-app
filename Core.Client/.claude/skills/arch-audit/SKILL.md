---
name: arch-audit
description: Audits this React/TypeScript/Vite admin starter for violations of its established conventions — the mandatory rules in this repo's own CLAUDE.md (single API client, no Axios, no raw fetch in components, handleResponse/ApiResponse shape, feature anatomy, exported prop interfaces, no `any`, path alias, route/nav wiring, kit/core untouched) plus the workspace-migration rules (platform-admin checks through authority, backend wire names only in the API layer) and performance/cleanliness checks (unused dependencies, dead exports, chatty mount-time fetching, per-row API calls). Invoke whenever a developer asks to check the code for rule violations, run an architecture audit, verify a new feature follows conventions, review whether a page was added correctly, check for unused packages, chatty/redundant network requests, or clean up dead code. Triggers on "does this violate our rules", "check if we're following conventions", "audit the frontend", "are we doing this right", "check the new feature for issues", "did I break any rules", "find unused packages", "find chatty/redundant API calls", or "clean up dead code". Use proactively after any new feature/page is added.
---

# Frontend Convention Auditor

Scans this codebase for violations of the rules this repo's own `CLAUDE.md` declares mandatory
(its "Rules (mandatory)", "Feature Anatomy" and "HTTP / API Layer" sections), operationalized as
greppable checks — the same role the backend's `arch-audit` skill plays for its Clean
Architecture rules. Stack: React 19 + TypeScript + Vite 7, Tailwind v4, Zustand, no test runner.

This repo **is** the starter, so every feature under `src/features/` is in scope — there is no
"starter-owned, don't touch" exclusion here (projects built on top of this starter, like PMS,
carve that exclusion out in their own copy of this skill).

## Layers and what lives where

```
src/core/            → ApiClient/ApiResponse/TokenProvider interfaces + re-exports. Do not modify.
src/kit/             → UI component library + layout templates + nav config. Never modify (except
                       navigation.config / navigation-icon.config entries when adding a page).
src/domain/          → business interfaces (IUser, IWorkspace…), base entities, constants.
                       src/domain/mock/ is dead code — nothing may import it.
src/infrastructure/  → HTTP client (ApiClient, ApiProvider, HandleResponse) + api/*.ts functions.
                       All HTTP calls live in api/*.ts.
src/features/        → page shells + hooks/ + interfaces/ + sections/. Where new work goes.
src/store/           → Zustand stores.
src/routing/         → route guards (ProtectedRoute, PublicRoute, AuthorityGuard) and rendering.
src/configs/         → app/endpoint/routes config.
src/auth/            → AuthProvider (token decoding → user + authority), useAuth.
```

## Targeted vs full audit

**Read the user's request first.** Two modes:

- **Full audit** (default): "audit the frontend", "check everything" — run all rules.
- **Targeted check**: user names rules or a feature — e.g. "check the new workspace drawer",
  "are we using any anywhere?" — run **only the relevant rules**, scoped to those paths, and say
  so at the top: *"Checking Rule N and Rule M only (as requested). Run a full audit for complete
  coverage."*

---

## The rules to audit

For every rule: run the Grep, read flagged files for context, then record findings. If nothing is
found, mark it clean.

---

### Rule 1 — No Axios or any alternative HTTP client

**Grep**: `axios|node-fetch|superagent|\bky\b` across `src/**/*.ts(x)` and `package.json`
dependencies.
**Violation**: Any import of, or dependency on, an HTTP library other than the Core `apiClient`.

---

### Rule 2 — No raw `fetch` inside components or hooks

**Grep**: `\bfetch\(` in `src/features/`, `src/kit/`, `src/routing/`, `src/hooks/`, `src/auth/`
(excluding `src/infrastructure/` and `src/core/`).
**Violation**: A component, hook, or section calling `fetch(...)` instead of an
`src/infrastructure/api/*.ts` function.

---

### Rule 3 — HTTP calls only under `src/infrastructure/api/*`

**Grep**: `apiClient\.(get|post|put|patch|delete|del)\(` outside `src/infrastructure/`.
**Violation**: Feature code reaching for `apiClient` directly instead of importing a named
`api[Verb][Resource]` function.

---

### Rule 4 — API functions return the Core result shape, never a raw DTO

**Check**: every exported function in `src/infrastructure/api/*.ts`.
**Violation**: A function returning the raw `await apiClient.get(...)` response, or raw
`res.data`, without `handleResponse<ApiResponse<T>>(raw)`.
**Fix**: Wrap in `handleResponse<ApiResponse<T>>(raw)`.

---

### Rule 5 — No new/duplicate response envelopes

**Grep**: `interface \w*Response\b|type \w*Response\b` outside `src/core/`.
**Context check**: A feature-local type that re-declares the envelope (`status`/`data`/`message`
style fields) instead of using `ApiResponse<T>` is a violation. A type describing only the
payload `T` is fine.

---

### Rule 6 — `src/core/` and `src/kit/` are not modified

`CLAUDE.md`: "Do not restructure `src/core/` or `src/kit/`" and "kit/ — UI component library
(never modify)".

**Check**: `git diff origin/stage --stat -- src/core src/kit` (or `git log -p` for the range under
review).
**Violation**: Any change under `src/core/`, or under `src/kit/` other than new entries in
`src/kit/configs/navigation.config/index.ts` and `src/kit/configs/navigation-icon.config.tsx`.

---

### Rule 7 — Props interfaces exported from the feature's `interfaces/index.ts`

`CLAUDE.md`: "Export every component's props interface from its own `interfaces/index.ts`."

**Grep**: `\(\{[^)]*\}:\s*\{` and `type Props =|interface Props\b` in `src/features/**/*.tsx`.
**Violation**: Inline prop shapes or a props type declared in the component file instead of the
feature's (or sub-page's) `interfaces/index.ts`.
**Known exception**: `src/features/account/roles-permissions/` uses `types.ts` instead of
`interfaces/index.ts` (documented in `CLAUDE.md`).

---

### Rule 8 — No `any`

**Grep**: `:\s*any\b|<any>|as any\b` across `src/**/*.ts(x)`, excluding `*.d.ts`.
**Violation**: Any explicit `any`. `unknown` narrowed by a type guard is the correct alternative.

---

### Rule 9 — Feature anatomy

Per `CLAUDE.md` "Feature Anatomy":

- Each feature root (and each sub-page folder such as `users/create`, `users/edit`,
  `users/details`, `account/settings`, `notifications/compose`) has `index.tsx`,
  `hooks/index.ts(x)` and `interfaces/index.ts`.
- `sections/[Name]/` are presentational: they receive props only. They do **not** need their own
  `hooks/` folder.
- `src/features/users/form/` is a shared form folder, not a page — exempt.
- `src/features/account/roles-permissions/` is the documented deviation (`constants.ts`,
  `types.ts`, named hook files, local store) — exempt.

**Violation**: A feature/sub-page folder missing `hooks/index.ts(x)` or `interfaces/index.ts`;
a `sections/*` file that calls an API function, owns `useEffect`-driven data loading, or imports
from `@/infrastructure/api`.

---

### Rule 10 — Page shells contain no state or API calls

`CLAUDE.md`: "Page components (`features/*/index.tsx`) must not contain state or API calls —
delegate to the feature hook."

**Grep** in `src/features/**/index.tsx` (page shells, not `sections/**`): `useState|useEffect|api[A-Z]\w*\(`.
**Violation**: Any page shell holding state, effects, or calling an API function. Wrapper markup
composing sections is fine.

---

### Rule 11 — No mock data reintroduced

`CLAUDE.md`: `src/domain/mock/` is dead code; nothing imports it; `enableMock` is `false`; the
dashboard's inline static data in `src/features/dashboard/analytic/hooks/index.ts` is the one
documented exception (it has no API).

**Grep**: `domain/mock` across `src/`; `enableMock:\s*true` in `src/configs/app.config.ts`;
`MockApiClient` across `src/`.
**Violation**: Any import from `src/domain/mock/*`, `enableMock: true`, or a reintroduced mock
client.

---

### Rule 12 — Use the `@/` alias, not cross-feature relative imports

`CLAUDE.md`: "Use it everywhere — no relative `../` imports across feature boundaries."

**Grep**: `from ['"]\.\./\.\./` across `src/**/*.ts(x)`.
**Violation**: A `../../` import that leaves the current feature folder (e.g.
`../../domain/interfaces/IUser` → `@/domain/interfaces/IUser`). `./` and a single `../` inside
one feature are fine.

---

### Rule 13 — New pages are fully wired: route + nav entry + icon

Per `CLAUDE.md` "Adding a New Page".

**Check**: For each route in `src/configs/routes.config/routes.config.ts` (`protectedRoutes`):
1. A nav item exists in `src/kit/configs/navigation.config/index.ts` (unless intentionally
   nav-less: detail/create/edit sub-pages, `/workspaces/new`, `/invite/:token`).
2. Every nav item's icon key is registered in `src/kit/configs/navigation-icon.config.tsx`.
3. The route's `authority` matches the nav item's `authority` (a nav link shown to users the route
   then rejects is a bug).
**Violation**: A top-level route with no nav entry, an unregistered icon key, or mismatched
authority between route and nav.

---

### Rule 14 — No unused npm packages

1. List `dependencies`/`devDependencies` in `package.json`.
2. Grep each package's import across `src/**/*.ts(x)` (and `vite.config.ts`, `eslint.config.mjs`,
   `postcss.config.cjs`, `tailwind.config.cjs` for tooling).
3. Zero matches anywhere = unused. Config-only tooling (`vite`, `typescript`, `eslint*`,
   `prettier`, `@vitejs/*`, `postcss*`, `tailwindcss`, `@tailwindcss/*`, type-only `@types/*`)
   is exempt.

---

### Rule 15 — No dead exported components, hooks, or functions

1. **Grep**: `^export (default )?(function|const|class) (\w+)` in `src/features/`, `src/hooks/`,
   `src/domain/`, `src/infrastructure/api/` (exclude `src/kit/`, `interfaces/index.ts` type-only
   exports, and `src/domain/mock/`).
2. Grep the rest of `src/` for imports of each name.
3. Only the declaration itself = dead.

**False positives to exclude**: names consumed through a barrel file (`src/features/index.ts`,
`src/core/index.ts`); page components referenced only by `routes.config` lazy `import()` paths;
`src/features/demo/`.

---

### Rule 16 — No chatty mount-time fetching; no per-row API calls

1. For each `hooks/index.ts(x)`, count distinct API calls fired unconditionally on mount.
2. **Fine**: a page's main list/detail call plus 1–2 small reference lookups (roles, workspaces
   for a filter dropdown) in parallel.
3. **Violation**: 3+ independent same-weight fetches on mount for a page where a
   `currentView`/`activeTab` state decides which one is shown — most of that data may never be
   looked at. Prime candidate to check: `src/features/account/settings/` (a PMS audit in 2026-10
   found exactly this shape in the copy of that page PMS inherited from this starter).
   **Fix**: lazy-load each tab's data the first time it's opened (track loaded tabs in a
   `useRef<Set<…>>`), or consolidate behind one composite endpoint.
4. **Violation (N+1)**: a `.map()`/`forEach` that issues one API call per item, e.g.
   `Promise.all(ids.map(apiDeleteUser))` for a bulk action, or one
   `apiGetWorkspaceMembers(id)` per row of the Super Admin workspaces table. **Fix**: a bulk or
   list endpoint (raise it as a backend request).

---

### Rule 17 — Platform-admin checks go through authority, never role level

Since the backend's workspace migration (Stage A), platform administration is
`User.IsPlatformAdmin`, carried in the token's `platform_admin` claim; `role_level` is the
caller's role **in the current workspace** and is never `0` any more.

- The current user's platform status: the `super_admin` authority (derived in
  `src/auth/AuthProvider.tsx` from `platform_admin === "true"`), checked via route/nav
  `authority` or `user.authority?.includes('super_admin')`.
- Another user's platform status: `IUser.isPlatformAdmin`.

**Grep**: `roleLevel\s*(===|==|<=|<)\s*0|role_level|level\s*===\s*0` across `src/`.
**Violation**: Any check that infers "platform admin / super admin" from a role level of 0.
**Allowed (transitional, flag as info only)**: the `role_level === 0` fallback in
`AuthProvider.deriveUserFields` and the `roleLevel === 0` fallback next to `isPlatformAdmin` in
`users/sections/UsersTableSection` — both exist only until the frontend's Stage A screens task
(FE-3) removes them. A display mapping that labels a role's own level (e.g. the Roles table) is
not a violation.
**Not this rule**: `roleLevel <= 1` meaning "Admin of this workspace" (workspace switcher,
members drawer) is correct.

---

### Rule 18 — Backend wire names stay in the API layer

The backend still sends tenant-era names (`tenantId`, `/tenants/...`, the `tenant_id` claim)
until its Stage C rename. The app code uses workspace names; the translation happens in one
place so the later contract switch touches only those files.

**Grep**: `tenant` (case-insensitive) across `src/`.
**Allowed locations**: `src/infrastructure/api/*` (DTOs and wire-to-app mappers),
`src/configs/endpoint.config.ts` (routes), the claim read in `src/auth/AuthProvider.tsx`, and
comments explaining a mapping.
**Violation**: Any other hit — a component, hook, interface, prop, or visible string using
"tenant".
**Applies once** the frontend internal rename (FE-2, branch `ws/fe-rename`) is merged into
`stage`. Before that, report the hit count per folder as info only, not as violations.

---

## Report format

```
# Frontend Convention Audit Report

## Summary
X violation(s) found across Y rule(s). Z rule(s) passed cleanly.

## Violations

### [Rule N] <Rule Name>
**File**: `src/path/to/file.tsx` (line ~N)
**Issue**: One sentence describing what's wrong.
**Fix**: One sentence on how to correct it.

(repeat for each violation)

## Info (not blocking)
- [Rule 17] transitional role_level fallback still present in AuthProvider.tsx:81

## Clean Rules
- Rule 1 ✓ — No Axios found
- Rule 8 ✓ — No `any` usage
... (list only the rules with zero violations)

## Verdict
PASS — no violations found.
  — or —
FAIL — N violation(s) need to be addressed before merging.
```

Keep the report tight. One finding per violation. No padding.

---

## Scoping the audit

By default, audit the whole `src/` tree. When the user asks about a feature or a branch's changes,
scope the greps to those paths (for a branch: `git diff --name-only origin/stage...HEAD`) and
note clearly in the report that only a subset was checked. This skill reports; it does not fix.
Apply fixes only when the user asks, one finding at a time.
