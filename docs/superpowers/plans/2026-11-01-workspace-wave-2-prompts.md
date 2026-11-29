# Workspace Migration — Wave 2 Prompts

**Date:** 2026-11-01
**Spec:** `docs/superpowers/specs/2026-10-25-workspace-migration-design.md`
**Previous wave:** `docs/superpowers/plans/2026-11-01-workspace-wave-1-prompts.md` (merged into `stage`)

| Task | Repo | Branch | Scope |
|---|---|---|---|
| W2-BE | backend | `ws/stage-a-2` | Spec batches **A3 + A4 + A5**: every remaining permission check through memberships, notification recipients, `POST /users`, drop `Users.TenantId`/`RoleId` |
| W2-FE | frontend | `ws/fe-rename` | FE-2: rename Tenant → Workspace inside the frontend, wire names isolated in the API layer, no behaviour change |

Both run in parallel. They touch different repos, and W2-FE changes no API calls.

## Architect decisions for this wave (not in the spec, or refining it)

1. **User records keep their field names.** After `Users.TenantId`/`RoleId` are dropped, `UserResponse.tenantId`,
   `roleId` and `roleLevel` are filled from a membership:
   - the workspace given in the request's `tenantId` filter, if any;
   - otherwise the caller's current workspace, if the user is a member there;
   - otherwise (platform admin looking at someone outside their workspace) the user's oldest active membership.
   `UserResponse` also gains `isPlatformAdmin: boolean` and `workspaceCount: number`.
2. **`GET /tenants`:** a platform admin gets every workspace; everyone else gets the workspaces they are an
   active member of (not a 403: the Users page uses it for its workspace filter).
3. **`PUT /users/{id}` with `roleId` + `tenantId`** (platform admin only) changes that user's role in that
   workspace's membership. The user must already be a member: otherwise 422 `Users.NotAMember`. It never
   moves people between workspaces. Adding people stays with invites/add-member.
4. **Notifications:** a non-platform sender can target only their current workspace (`ByTenant` with
   exactly that id) or users who are active members of it (`ByUser`). Platform admins can target anything.
5. **Identity writes** (`PUT/DELETE /users/{id}`, restore, reset-password, admin avatar) are platform-admin only.
   `UserScopeAuthorizer` becomes that single gate.

---

## W2-BE — Stage A batches A3 + A4 + A5

```text
You are working in D:\Work\Projects\starter\dotnet-backend-starter (.NET 10, Clean Architecture, CQRS with MediatR, PostgreSQL, xUnit + Testcontainers). You are implementing part of an agreed architecture; an architect will review your branch afterwards. Docker must be running for the tests.

READ FIRST, in full
1. CLAUDE.md. Follow its rules: Result pattern, never read claims in handlers (use ICallerContextService), DI only in DependencyInjection.cs, EF migrations always with --project Core.Infrastructure --startup-project Core.Api, stable seed GUIDs, UTC only.
2. Plan.md, the "Phase 19" section, especially "Finishing pass".
3. docs/superpowers/specs/2026-10-25-workspace-migration-design.md: the whole spec, especially Decision 4 ("Scoping rules after the change") and the Stage A table.
4. docs/superpowers/plans/2026-11-01-workspace-wave-2-prompts.md: the "Architect decisions for this wave" section. Those decisions override the spec where they differ.

WHERE THINGS STAND
Batches A1 and A2 are merged into `stage`: User.IsPlatformAdmin, User.LastWorkspaceId, RefreshToken.CurrentWorkspaceId, and CallerContextService resolves role/permissions from the WorkspaceMembership of the session's workspace. CallerContext.TenantId IS the session workspace id. User.TenantId/User.RoleId still exist as legacy mirrors, written in places marked `// TODO(A5): remove`. Keep the old names (Tenant, TenantId) everywhere; renaming is a later task. Do NOT touch GetTenantChildrenQuery, CreateTenantCommand, ParentTenantId or tenants.manage: a later task (Stage B) deletes them.

TASK: batches A3, A4, A5, in that order, each its own commit.

A3: every remaining permission check through memberships (spec Decision 4)
- UserScopeAuthorizer: identity writes are platform-admin only. Platform admin → success; anyone else → 403 `Users.PlatformAdminOnly`. It no longer uses ITenantService. Used by UpdateUser, DeleteUser, RestoreUser, ResetPassword, UploadAvatar/DeleteAvatar for another user.
- GetUserById: platform admin, or the target shares at least one active membership with the caller (same "connections" rule GetUsersQuery already uses via IWorkspaceMembershipRepository.GetConnectedUserIdsAsync); otherwise 403 `Users.OutOfScope`.
- Roles:
  * GetRoles: global roles (TenantId null) + custom roles where TenantId == caller.TenantId; platform admin sees all.
  * CreateRole/UpdateRole/AssignRolePermissions: a non-platform caller may only touch custom roles of their current workspace (TenantId == caller.TenantId; CreateRole forces it) and needs roles.manage; global roles are platform-admin only. Keep the existing level checks and "only grant permissions you hold".
  * Delete GetAssignableRolesQuery and GET /roles/assignable entirely (the frontend no longer calls it; GET /tenants/{id}/assignable-roles replaces it).
- Activity log (GetActivityLog): non-platform callers see only entries with TenantId == caller.TenantId; a tenantId filter onto any other workspace is 403 `Activity.OutOfScope`. Platform admin unchanged.
- Tickets: AssignTicket requires the assignee to hold an active membership in the ticket's workspace (403 `Tickets.AssigneeNotMember`); a non-platform caller may only act on tickets of their current workspace. Check GetTickets/GetTicketById/UpdateTicketStatus/AddComment use caller.TenantId (the session workspace) and not the tree.
- GetTenants: architect decision 2 (platform admin: all; others: workspaces they're an active member of).
- After A3, ITenantService may only be used by GetTenantChildrenQuery and CreateTenantCommand. Grep to prove it.
- Commit: `feat(workspace): A3 scope roles, activity, tickets and users through memberships`.

A4: notifications and POST /users
- SendNotification: architect decision 4. ByTenant recipients come from active memberships of those workspaces (active, non-deleted users), not User.TenantId. Replace UserRepository.GetActiveUserIdsByTenantIdsAsync with a membership-based query.
- POST /users (CreateUser): platform admin only (403 `Users.PlatformAdminOnly` otherwise); `tenantId` and `roleId` required (422 if missing); the role must be global or belong to that workspace; creates the WorkspaceMembership in the same SaveChanges, sets LastWorkspaceId to that workspace.
- Orphan backfill migration: every user with no WorkspaceMembership at all gets a new "Personal" workspace and an Admin membership in it (same SQL shape as migration 20260905161816_AddWorkspaceMembershipsAndBackfill), and LastWorkspaceId pointing at it.
- Commit: `feat(workspace): A4 membership-based notification recipients and user creation`.

A5: drop Users.TenantId and Users.RoleId
- Remove User.TenantId, User.Tenant, User.RoleId, User.Role, Tenant.Users, Role.Users and their EF configuration; one migration that drops the two columns, their indexes and FKs. Read it: only those drops.
- Remove every `// TODO(A5)` mirror write. Let the compiler find every remaining reader and convert it:
  * UserQueryRepository / GetUsersQuery / GetUserById / GetUserWorkspaces: implement architect decision 1 (tenantId/roleId/roleLevel from the right membership; add isPlatformAdmin and workspaceCount to UserResponse). The non-platform "hide users at or above my level" filter in GetUsersQuery compares against the membership level in the caller's current workspace.
  * UpdateUser: architect decision 3 for roleId/tenantId.
  * Activity-log calls that passed user.TenantId pass caller.TenantId (or the workspace the action happened in), or null for account-level events (register, verify email, password reset).
  * CoreDbContext HasData seed user and DatabaseSeeder: no RoleId/TenantId.
- UserRepository.GetPermissionNamesAsync (joins on User.RoleId) is dead after A2. Delete it if nothing uses it.
- Commit: `feat(workspace): A5 drop legacy User.TenantId and RoleId`.

TESTS
- Baseline first: `dotnet test` on the fresh branch must be fully green (440 tests). Any failure at the end is yours.
- For each batch, update existing tests that relied on the tree or on User.TenantId/RoleId so they seed WorkspaceMembership rows. Never weaken an assertion; if a test asserted behaviour that this wave deliberately changes (e.g. a workspace Admin resetting a password), rewrite it to assert the new rule and say so in the report.
- New tests, at minimum:
  * workspace Admin gets Users.PlatformAdminOnly on update/delete/restore/reset-password/avatar of a member; platform admin succeeds;
  * GetUserById: connected user OK, unconnected user 403, platform admin OK;
  * a custom role of workspace A is invisible and not editable from workspace B;
  * activity log: a non-platform caller never sees another workspace's entries;
  * AssignTicket to a non-member is refused;
  * a ByTenant notification reaches a member who is currently switched into a DIFFERENT workspace (spec bug 2);
  * POST /users creates the membership, and the new user appears in that workspace's members and can log in (spec bug 3);
  * a non-platform sender cannot target another workspace or a non-member;
  * UserResponse for a user with two memberships shows the role of the filtered workspace, and of the caller's current workspace without a filter;
  * invariant: after the A4 migration, no user without at least one active membership (query the DB in a test).
- `dotnet build` + full `dotnet test` green after EACH batch.

STEPS
1. git fetch origin, then create branch `ws/stage-a-2` from `origin/stage`.
2. Baseline test run.
3. A3, A4, A5, each: implement, tests, build, full suite, commit. Apply each migration to the local dev database (connection string in Core.Api/appsettings.Development.json) and read each generated migration line by line.
4. Update the Bruno and Postman collections (api-collection-sync skill), own commit.
5. Run the arch-audit skill; fix what it reports in code you touched.
6. Start the API and verify by hand with three accounts (platform admin, workspace Admin, plain member): Users list and user detail as each; workspace Admin tries to reset a member's password (403); send a workspace notification and check a member who sits in another workspace receives it; platform admin creates a user in a workspace and that user logs in.
7. Push the branch.

RULES
- Push your branch to origin. Do NOT open a PR, merge, or push to `stage`. Do not rewrite history after pushing.
- Out of scope: Stage B (tree removal, CreateTenant, GetTenantChildren, tenants.manage), any renaming, any frontend change.
- Don't quietly deviate from the spec or the architect decisions. If one is wrong or incomplete, make the smallest reasonable choice, mark it with a code comment, and list it under Deviations. If it would change behaviour users can see beyond what's described, stop and ask.

FINISH WITH THIS HANDOFF REPORT (exact headings)
## Handoff: W2-BE
- Branch / base commit / head commit:
- Commits (hash + subject):
- A3, what changed per area (users, roles, activity, tickets, tenants):
- A4, what changed (notifications, POST /users, orphan migration):
- A5, what changed (columns dropped, readers converted):
- Proof ITenantService is only used by GetTenantChildren and CreateTenant (grep output):
- Migrations: names, what each does, applied locally (yes/no), drops checked (yes/no):
- New tests (class.method) and what each proves:
- Existing tests changed and why (call out any whose expected behaviour changed):
- Test results: baseline vs final (passed/failed/skipped):
- Manual verification: what you did and what you saw:
- API contract changes for the frontend (every request/response field, status code and error code that changed, endpoint removed):
- Deviations from the spec / architect decisions:
- Open questions / risks for Stage B:
```

---

## W2-FE — Rename Tenant → Workspace inside the frontend

```text
You are working in D:\Work\Projects\starter\react-admin-starter (React + TypeScript + Vite + Tailwind). Read CLAUDE.md first and follow its rules. An architect will review your branch afterwards.

CONTEXT
The app is moving from "tenants" to Notion-style "workspaces". The backend still uses the old names on the wire and will keep them for a while: JSON fields `tenantId`, routes `/tenants/...`, the `tenant_id` claim (it also sends `workspace_id` now). A later task switches the wire names. Your job is the internal rename only, with NO behaviour change and NO change to what goes over the wire.

TASK
1. git fetch origin, then create branch `ws/fe-rename` from `origin/stage`.
2. Keep every wire name in ONE place:
   - the API layer: src/infrastructure/api (+ src/configs/endpoint.config.ts for routes);
   - the claim read in src/auth/AuthProvider.tsx.
   Map wire shapes to app shapes there (for example a `toWorkspace()` / `toUser()` mapper turning `tenantId` into `workspaceId`, and the reverse for request bodies and query strings), so a later contract switch only touches those files.
3. Rename everything else:
   - ITenant → IWorkspace (src/domain/interfaces), and `IUser.tenantId` → `workspaceId`;
   - merge src/infrastructure/api/tenantApi.ts into the existing workspaceApi.ts (one file per domain; keep function names meaningful, e.g. apiGetWorkspaces);
   - props, state, variables, form field names and types named tenant/tenants/tenantId across features: users (list, filter, create, edit, details, form sections), roles, notifications (compose, sent), activity-log, workspaces, workspace-switcher;
   - component and file names such as RoleTenantSection → RoleWorkspaceSection, CreateRoleTenantSection → CreateRoleWorkspaceSection;
   - src/domain/mock is dead code (see CLAUDE.md): delete tenantsData.ts if nothing imports it, otherwise rename it.
   - User-visible text already says "Workspace"; fix any leftover "Tenant"/"tenant" in visible text you find, e.g. the user edit form's "No tenant (global)" option label becomes "No workspace". Do not remove that option; that's a behaviour change for a later task.
4. Don't change behaviour: same requests, same payloads, same screens. The backend is changing in parallel (it adds `isPlatformAdmin` and `workspaceCount` to user records); pass through any new fields you see but don't build UI on them.
5. When done, `grep -rni tenant src` must only hit: the API-layer mappers/DTOs, endpoint.config.ts routes, the claim read in AuthProvider, and comments explaining the mapping. List every remaining hit in your report.
6. `npm run build` must pass. Run `npx eslint` and `npx prettier --check` on the files you changed: no new errors or warnings compared with origin/stage (the repo has many pre-existing lint/prettier issues; don't fix files you didn't touch).
7. Run the app against the local backend (`dotnet run --project Core.Api` in D:\Work\Projects\starter\dotnet-backend-starter on branch `stage`) and click through: Users list (workspace column + filter), user create, edit, details, Roles, Notifications compose (By Workspace) and sent, Activity log filters, Workspaces console, workspace switcher. Each must behave exactly as on `stage`. Stop the dev server when you're done.
8. Commit in reviewable chunks: API layer + types first, then each feature, e.g. `refactor(api): isolate tenant wire names in workspaceApi`, `refactor(users): rename tenant to workspace`.

RULES
- Push your branch to origin. Do NOT open a PR, merge, or push to `stage`. Do not rewrite history after pushing.
- Out of scope: any backend change, any behaviour change, new UI.
- If the rename uncovers a real bug, don't fix it in this branch: list it in the report.

FINISH WITH THIS HANDOFF REPORT (exact headings)
## Handoff: W2-FE
- Branch / base commit / head commit:
- Commits (hash + subject):
- Where wire names live now (files + mapper functions):
- Renamed types, files and components (old → new):
- Remaining `grep -rni tenant src` hits and why each stays:
- build result; eslint/prettier on changed files vs origin/stage:
- Manual check: screens clicked and result:
- Bugs found but not fixed:
- Deviations from this prompt:
```

---

## Architect review checklist for wave 2

W2-BE:
- `ITenantService` only in GetTenantChildren/CreateTenant; no reader of `User.TenantId`/`RoleId` left (they don't exist).
- A5 migration drops only the two columns + their index/FKs; A4 orphan migration is idempotent and runs before A5.
- `UserResponse` derivation matches architect decision 1 exactly, with no N+1 when listing 200 users.
- Notifications: ByTenant recipients from memberships; non-platform targeting limited to the current workspace.
- Identity writes platform-admin only, including avatar endpoints for other users.
- Existing tests whose expected behaviour changed are listed and match Decision 4.
- Contract-change list is complete (it drives FE-3).

W2-FE:
- No change in requests: compare the network calls of each screen with `stage`.
- Wire names only in the API layer, endpoint.config.ts and AuthProvider.
- No new lint/prettier issues in changed files; build passes.
- `IUser.workspaceId` mapping covers list, details and edit flows; request bodies map back to `tenantId`.
