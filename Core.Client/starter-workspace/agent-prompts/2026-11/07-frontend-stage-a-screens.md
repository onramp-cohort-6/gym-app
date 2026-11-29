# 07 — Frontend: screens for the new access rules (Stage A contract)

**Repo:** `D:\Work\Projects\starter\react-admin-starter` · **Session:** NEW session
**Plan:** `starter-workspace/docs/workspace-migration.md` §1.3, §4, §7 (all of it), §10
**Read first:** `CLAUDE.md` (all — especially "Feature Anatomy", "HTTP / API Layer", "Rules
(mandatory)"); `.claude/skills/arch-audit/SKILL.md` Rules 17–18;
`.claude/skills/api-client-sync/SKILL.md`; `.claude/skills/git-chunk-commits/SKILL.md`.

The backend's Stage A is merged on backend `stage`. This prompt is written from the contract it
**actually shipped** (below). Build against that, nothing else. A parallel backend task (step 06)
is removing `POST /tenants` and `parentTenantId`; this prompt already moves off both, so you don't
depend on it.

## Contract as shipped (backend `stage`)

- **Token claims:** `workspace_id` (+ `tenant_id`, same value), `role_level` = role in the current
  workspace (**never 0**), `permission` ×N (all of them for platform admins), `platform_admin: "true"`
  only for platform admins.
- **`GET /api/v1/users`, `GET /api/v1/users/{id}`** → `UserResponse` adds `isPlatformAdmin: boolean`
  and `workspaceCount: number`. `tenantId`/`roleId`/`roleLevel` describe the user's membership in
  one workspace: the `?tenantId=` filter if given, else your current workspace, else (non-platform)
  a workspace you share with them / (platform admin) their oldest. A non-platform caller only sees
  users they share a workspace with.
- **`POST /api/v1/users`** — platform admin only (403 `Users.PlatformAdminOnly`); `tenantId` and
  `roleId` required (422 `Users.TenantRequired`); creates the user's membership.
- **`PUT /api/v1/users/{id}`** — platform admin only (403 `Users.PlatformAdminOnly`). `roleId` +
  `tenantId` together change the user's role in that existing membership; only one of them → 422
  `Users.RoleTenantPairRequired`; not a member → 422 `Users.NotAMember`; demoting the workspace's
  only Admin → 409 `Workspace.SoleAdmin`. There is **no** `isPlatformAdmin` field on this request.
- **`DELETE /users/{id}`, `POST /users/{id}/restore`, `POST /users/{id}/reset-password`,
  `POST|DELETE /users/{id}/avatar`** — platform admin only (403 `Users.PlatformAdminOnly`).
- **Removed:** `GET /api/v1/roles/assignable` (already unused here).
- **`GET /api/v1/tenants`** — platform admin: all workspaces; others: workspaces they're an active
  member of.
- **`POST /api/v1/workspaces`** `{ "name": string }` → `{ workspaceId, workspaceName, roleId,
  roleName }`. The caller becomes the new workspace's Admin member. (Already used by
  `apiCreateWorkspace`.)
- **Any request** whose session membership/workspace was removed or deactivated → 401
  `Auth.WorkspaceAccessRevoked`. The next `/auth/refresh` puts the session in another workspace
  (new `workspace_id`), or fails with 401 `Auth.NoUsableWorkspace` when the user has none left.
- **Notifications (pre-existing, unchanged):** enums are **numbers** on the wire —
  `type`: Info 0, Success 1, Warning 2, Error 3, Announcement 4; `targeting.scope` / `targetScope`:
  All 0, ByTenant 1, ByUser 2; `channels` is a flags number (Internal 1, Email 2, SMS 4,
  WhatsApp 8). `GET /notifications/sent` rows have `recipientCount`; `GET /notifications/sent/{id}`
  has `totalRecipients` (not `recipientCount`).

## Setup

```bash
git fetch && git switch -c ws/fe-stage-a origin/stage
```

## Rules

- Allowed: `src/features/users/`, `src/features/workspaces/`, `src/features/account/settings/`,
  `src/features/notifications/`, `src/features/workspace-switcher/`, `src/auth/`, `src/hooks/`,
  `src/infrastructure/api/`, `src/infrastructure/http/client/ApiClient/` (item 6 only),
  `src/domain/interfaces/`, `src/configs/routes.config/`, `src/kit/configs/navigation.config/`
  (authority only).
- Forbidden: `src/core/`, the rest of `src/kit/`, `.claude/`, `starter-workspace/`, the backend
  repo, renaming wire names (they stay `tenantId`/`/tenants`/`tenant_id` inside the API layer until
  step 09).
- Wire names stay in the API layer (`src/infrastructure/api/*`, `endpoint.config.ts`, the claim
  read in `AuthProvider`) — arch-audit Rule 18.
- No new npm packages.
- Commits: conventional, one per item, **no AI attribution of any kind**.
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **Identity actions are platform-admin only** — `src/features/users/` (list, details, create,
   edit), `src/configs/routes.config/routes.config.ts`.
   - Users list row actions **Edit, Reset password, Delete/Deactivate, Restore** and the
     "Add user" entry point: shown only when the current user has the `super_admin` authority.
   - User details: the Edit button only for `super_admin`.
   - Routes `/users/new` and `/users/:id/edit`: `authority: ['super_admin']` (the list and details
     stay open to everyone with `users.read`).
   - For everyone else, add one clear way to manage people: a **"Manage members"** button on the
     Users page that opens `/account/settings?view=workspaces` (item 2).

2. **Deep link to the Workspaces settings tab** — `src/features/account/settings/hooks`.
   `/account/settings?view=<view>` opens that tab when `<view>` is a valid `SettingsView`
   (fallback `profile`). Changing tabs doesn't need to update the URL.

3. **Create user form** — `src/features/users/create/`, `src/features/users/form/`.
   - Remove the "No workspace" option; workspace is required (form validation message:
     "Select a workspace"). The role select stays disabled until a workspace is chosen (already
     done in step 03).
   - Map backend errors to readable messages: `Users.TenantRequired` → "Select a workspace",
     `Users.PlatformAdminOnly` → "Only a platform admin can create users".

4. **Edit user form** — `src/features/users/edit/`, `src/features/users/form/`.
   - Remove the "No workspace" option.
   - Send `roleId` + workspace **only when the role was actually changed** in the form (compare
     with the loaded values). A name-only edit must not send them.
   - Error messages: `Workspace.SoleAdmin` → "This is the workspace's only admin — promote someone
     else first", `Users.NotAMember` → "This user isn't a member of that workspace",
     `Users.PlatformAdminOnly` → "Only a platform admin can edit users".
   - The workspace select on the edit form now means "which membership's role to change". Label
     it "Workspace (role applies here)" and list only workspaces the user is a member of
     (`GET /users/{id}/workspaces` = `apiGetUserWorkspaces`).

5. **Platform admin status from the new field, no more role level 0** — `src/auth/AuthProvider.tsx`,
   `src/domain/interfaces/IUser.ts`, `src/features/users/sections/UsersTableSection`.
   - `super_admin` authority comes from `platform_admin === "true"` only. Remove the
     `role_level === 0` fallback and its comment.
   - `IUser.isPlatformAdmin: boolean` (required) and `IUser.workspaceCount: number` (required);
     map both in `toUser()`.
   - Users list: a small "Platform admin" badge next to the name when `isPlatformAdmin`; remove
     the `roleLevel === 0` fallback in the delete guard.
   - After this item, arch-audit Rule 17 must report **no** `roleLevel === 0` / `role_level` 0
     checks anywhere (not even as "transitional").

6. **Workspace access revoked** — `src/infrastructure/http/client/ApiClient/index.ts`,
   `src/auth/AuthProvider.tsx`, `src/features/workspace-switcher/`.
   - When a request fails with 401 `Auth.WorkspaceAccessRevoked` and the automatic refresh
     succeeds with a **different** `workspace_id`: retry the request once (existing behaviour), the
     workspace switcher reloads, and a toast says "You no longer have access to <old name>.
     Switched to <new name>." (fall back to "…your previous workspace" if the old name isn't known).
   - When the refresh fails with 401 `Auth.NoUsableWorkspace`: sign out and show "You're no longer
     a member of any workspace. Contact your administrator." on the sign-in page.
   - It must not loop: at most one refresh per failing request (the shared refresh promise already
     exists — keep using it).
   - Keep the HTTP client free of UI imports: emit an event or call a callback that `AuthProvider`
     / the switcher handle; the toast is shown from React code.

7. **Super Admin console creates workspaces with `POST /workspaces`** —
   `src/features/workspaces/hooks`, `src/infrastructure/api/workspaceApi.ts`,
   `src/configs/endpoint.config.ts`.
   - Use `apiCreateWorkspace(name)`; delete `apiAdminCreateWorkspace` (its `POST /tenants` is being
     removed in step 06).
   - After creating, the console shows a success toast "Workspace created — you're its admin" and
     refreshes the list and the workspace switcher.
   - Remove `parentTenantId` from `WorkspaceWire` and anything reading it.

8. **Notifications: numbers on the wire, labels in the app** —
   `src/infrastructure/api/notificationApi.ts`, `src/hooks/useNotificationHub.ts`,
   `src/domain/interfaces/INotification.ts`, `src/features/notifications/`.
   - Map `type` and `targetScope`/`targeting.scope` between the numbers above and the app's string
     unions (`NotificationType`, `TargetScope`) in the API layer, in both directions: send
     (`apiSendNotification`), sent list, sent detail, inbox list (`apiGetNotifications`) and the
     SignalR `notification.new` payload (export the mapper from `notificationApi.ts` and use it in
     `useNotificationHub`). Accept a string too (defensive), never emit one.
   - Sent detail: map wire `totalRecipients` → `recipientCount`.
   - Result: Compose actually sends (no 400), the sent table's Type and Scope columns show labels
     and styles, the detail page shows the recipient count.

## Verify

```bash
npm ci
npx tsc --noEmit -p tsconfig.json        # 0 errors
npm run build
npx eslint $(git diff --name-only origin/stage...HEAD -- '*.ts' '*.tsx')   # no new errors/warnings vs the same files on origin/stage
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

- Run the `api-client-sync` skill against `../dotnet-backend-starter` at `origin/stage` (read it
  with `git -C ../dotnet-backend-starter show origin/stage:<path>`, don't switch that checkout):
  no stale route, no field drift in users, workspaces, notifications.
- Run the `arch-audit` skill on the changed files: Rules 17 and 18 clean.
- Manual (backend `stage` running, `npm run dev`; stop both when done — never stop processes you
  didn't start):
  1. Platform admin: Users list shows badges and all actions; create a user in a workspace; edit a
     user's role in one of their workspaces; try to demote a workspace's only Admin → readable error.
  2. Workspace Admin (not platform admin): Users list has no edit/delete/reset/restore, no
     "Add user"; "Manage members" opens Settings → Workspaces; `/users/new` is blocked.
  3. Remove that workspace Admin from their current workspace (as platform admin, other browser)
     → their next action shows the "no longer have access… switched to…" toast.
  4. Notifications: compose → send to the current workspace succeeds; Sent shows Type/Scope labels;
     detail shows the recipient count.

## Report

- Per item: done / partial / skipped — commit hash — one line.
- Verify output: tsc, build, eslint counts (branch vs stage for the same files), attribution grep.
- `api-client-sync` result (findings or "clean") and `arch-audit` Rules 17–18 result.
- Contract assumptions: anything in the backend that didn't match the "Contract as shipped" section.
- Manual checks 1–4: what you did and what you saw.
- Deviations and open questions.
