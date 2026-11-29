# 09 — Frontend: switch to the workspace contract (FE-4)

**Repo:** `D:\Work\Projects\starter\react-admin-starter` · **Session:** NEW session
**Plan:** `starter-workspace/docs/workspace-migration.md` §8.3–§8.4 · Backend counterpart: step 08,
branch `ws/stage-c-backend` (reviewed and approved, not merged yet). **08 and 09 merge together**,
so this branch must work against `ws/stage-c-backend`, not against backend `stage`.
**Read first:** `CLAUDE.md` (HTTP / API Layer, Rules); the backend contract below.

Since step 05 the app speaks "workspace" everywhere except the wire. The tenant names now live in
about 30 lines across 11 files: the API functions in `src/infrastructure/api/`,
`endpoint.config.ts`, the claim reads, and one error-code map. The backend (step 08) renamed the
wire, so this step switches those lines and removes the translation code. **No screen or behaviour
changes.**

## Backend contract (as shipped on `ws/stage-c-backend` @ `d099b87`)

- **Routes:** `/api/v1/workspaces` — `GET` (list), `POST` (create), `PUT|DELETE /{workspaceId}`,
  `POST /{workspaceId}/leave`, `GET|POST /{workspaceId}/members`,
  `PUT|DELETE /{workspaceId}/members/{userId}`, `GET /{workspaceId}/assignable-roles`,
  `POST /{workspaceId}/invites`. The old `/api/v1/tenants/*` still answers until backend step 10
  removes it — **don't use it**.
- **Query:** `workspaceId` replaces `tenantId` on `GET /users` and `GET /activity`,
  `/activity/users/{id}`, `/activity/entities/{type}/{id}`. The old name is ignored now (no alias).
- **Request bodies:** `workspaceId` replaces `tenantId` in `POST /users`, `PUT /users/{id}`,
  `POST /roles`, `PUT /roles/{id}`. `targeting.workspaceIds` replaces `targeting.tenantIds` in
  `POST /notifications/send`.
- **Responses:** `workspaceId` replaces `tenantId` in user rows (list and detail), role rows,
  activity rows. `GET /workspaces` items are unchanged (`id`, `name`, `isActive`, `admins`).
- **Error codes:** `Users.TenantRequired` → `Users.WorkspaceRequired`,
  `Users.RoleTenantPairRequired` → `Users.RoleWorkspacePairRequired`,
  `Users.RoleTenantMismatch` → `Users.RoleWorkspaceMismatch`, `Roles.TenantRequired` →
  `Roles.WorkspaceRequired`, `Roles.TenantImmutable` → `Roles.WorkspaceImmutable`. Status codes
  unchanged. (`Users.WorkspaceRequired` is in practice answered earlier by the backend's validator
  as 422 `Validation.Failed`; keep the mapping anyway.)
- **Activity log:** `entityType` `"Tenant"` is now `"Workspace"`.
- **Unchanged:** enum numbers (`targetScope` 1 = by workspace, `recipientType` 1 = workspace),
  status codes, the `workspace_id` claim. The `tenant_id` claim is still sent but goes away in
  step 10.

If the backend answers differently from this list, stop and report it — don't work around it.

## Setup

Work in your **own worktree**, not the owner's main checkout (it has uncommitted files you must
not touch):

```bash
git -C D:/Work/Projects/starter/react-admin-starter fetch origin
git -C D:/Work/Projects/starter/react-admin-starter worktree add -b ws/fe-contract D:/Work/Projects/starter/react-admin-starter-09 origin/stage
cd D:/Work/Projects/starter/react-admin-starter-09
npm ci
```

## Rules

- Allowed: `src/infrastructure/api/`, `src/configs/endpoint.config.ts`, `src/auth/AuthProvider.tsx`,
  `src/@types/auth.ts`, `src/infrastructure/http/client/ApiClient/index.ts`, and the one error map
  in `src/features/users/create/hooks/index.tsx`. Touch another file only if `tsc` forces it, and
  say why in the report.
- Forbidden: `.claude/`, `starter-workspace/`, `src/core/`, `src/kit/`, the backend repo (other
  than running it, below), any UI or behaviour change.
- Commits: conventional, small, **no AI attribution of any kind** (no `Co-Authored-By`, no
  "Generated with", no mention of Devin/Claude/AI). Your tool may add these by itself — strip them
  before each commit and check with the grep in "Verify".
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **Routes** — `src/configs/endpoint.config.ts`: `workspaces: '/workspaces'`. `createWorkspace`
   is now the same path: remove that key and use `endpointConfig.workspaces` in
   `apiCreateWorkspace`. Update the comment ("Wire route still says `/tenants`…").

2. **Users** — `src/infrastructure/api/userApi.ts`: the wire type uses `workspaceId`; drop the
   `tenantId` → `workspaceId` translation in the mapper (keep the mapper if it still does other
   work); `apiGetUsers` sends `?workspaceId=`; create/update bodies send `workspaceId`.

3. **Roles** — `src/infrastructure/api/roleApi.ts`: same for role rows and the create/update
   bodies.

4. **Activity** — `src/infrastructure/api/activityApi.ts`: same for activity rows; the filter sends
   `workspaceId`.

5. **Notifications** — `src/infrastructure/api/notificationApi.ts`: send
   `targeting.workspaceIds`. Remove the leftover string handling for `'ByTenant'` (the backend sends
   numbers; keep the number mapping as it is).

6. **Error code** — `src/features/users/create/hooks/index.tsx`: `'Users.TenantRequired'` →
   `'Users.WorkspaceRequired'`. Check the other user/role screens for any of the five old codes
   (there should be none) and report.

7. **Claim** — `AuthProvider.tsx` and `ApiClient/index.ts` read only `workspace_id` (remove the
   `tenant_id` fallback, since step 10 stops sending it). Update the comment in `@types/auth.ts`.

8. **Result:** `git grep -n -i tenant -- src` prints **nothing**.

## Verify

```bash
npx tsc --noEmit -p tsconfig.json
npm run build
npx eslint $(git diff --name-only origin/stage...HEAD -- '*.ts' '*.tsx')   # no new errors or warnings vs origin/stage on the same files
git grep -n -i tenant -- src                                                # must print nothing
git diff --name-only origin/stage...HEAD | grep -E '^(\.claude|starter-workspace)/'   # must print nothing
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

**Manual checks against the step-08 backend** (part of Verify, can't be skipped):

```bash
git -C D:/Work/Projects/starter/dotnet-backend-starter fetch origin
git -C D:/Work/Projects/starter/dotnet-backend-starter worktree add --detach D:/Work/Projects/starter/dotnet-backend-09 origin/ws/stage-c-backend
```

In `D:/Work/Projects/starter/dotnet-backend-09`, set `ConnectionStrings__CoreDb` to the dev
connection string with `Database=starter_09` (**never** `starter-db`: it doesn't have the rename
migration yet), run `dotnet ef database update --project Core.Infrastructure --startup-project Core.Api`,
then `dotnet run --project Core.Api`. In your worktree: `npm run dev`. Sign in as the seeded
platform admin and check, with the browser's network tab (or the in-app browser):

1. No request goes to `/api/v1/tenants` anywhere in the app (open every screen below).
2. Super Admin workspaces console: list, create, rename, members (add, change role, remove),
   invite — all on `/api/v1/workspaces/...`, all succeed.
3. Users: list filtered by a workspace sends `?workspaceId=` and filters; create a user in a
   workspace; edit a user's role in a workspace; the workspace column/fields show the right names.
4. Roles: list shows each role's workspace; create a custom role in a workspace.
5. Activity log: filter by workspace sends `?workspaceId=`; a workspace rename shows up with entity
   type `Workspace`.
6. Notifications: compose → target "by workspace" → send succeeds; sent list and detail render.
7. Workspace switcher: switch workspaces; reload; still in the chosen workspace.

If no browser is available, do the checks at API level through the Vite proxy (curl against
`http://localhost:5173/api/...` with the same requests the app makes) and say so; also check the
built JS for `/tenants` with `grep -r "/tenants" build/` (must print nothing).

At the end: stop the servers you started, drop `starter_09`, remove the `dotnet-backend-09`
worktree. Leave your own `react-admin-starter-09` worktree in place.

## Report

- Per item 1–8: done / partial / skipped — commit hash — one line.
- Verify output: tsc, build, eslint counts (yours vs `origin/stage` on the same files), the three
  greps.
- Manual checks 1–7: what you did and saw (requests, status codes, screens), which browser setup,
  which database; "scratch DB dropped: yes/no".
- Any file outside the allowed list, and why.
- Anything in the backend that didn't match the contract above.
- Deviations and open questions.
