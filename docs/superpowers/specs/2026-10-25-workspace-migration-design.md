# Finishing the Workspace Migration — Design Spec

**Date:** 2026-10-25
**Status:** Draft, awaiting review
**Plan:** `Plan.md` Phase 19 (Identity / Membership Split) — closes its two open exit criteria,
plus the frontend half in `react-admin-starter/plan.md`

## Context

Phase 19 added `WorkspaceMembership` and `WorkspaceInvite`, workspace switching, self-service
workspace creation and member management. It was built **additively**: the old model was left
running underneath, so the app now has two organisation models at once.

| | Old model (still live) | New model (Phase 19) |
|---|---|---|
| Shape | Tree: `Tenant.ParentTenantId`, companies → branches | Flat: independent workspaces |
| Where a user belongs | `User.TenantId` (one) | `WorkspaceMembership` rows (many) |
| Where the role lives | `User.RoleId` (one, global) | `WorkspaceMembership.RoleId` (per workspace) |
| Admin scope | Own tenant + every descendant (`ITenantService`) | Workspaces you're a member of |

The bridge between them is `SwitchWorkspaceCommandHandler`, which **overwrites** `User.TenantId`
and `User.RoleId` with the target membership's values. `CallerContextService` then reads those
two columns, so every not-yet-migrated handler keeps working. This bridge causes real bugs today,
found while writing this spec:

1. **A SuperAdmin loses SuperAdmin by switching workspace.** `CreateWorkspaceCommandHandler`
   gives the creator an `Admin` membership. If a SuperAdmin creates a workspace and switches into
   it, `User.RoleId` becomes `Admin` and every SuperAdmin-only screen is lost until they switch
   back to a workspace where their membership role happens to be SuperAdmin. Platform role and
   workspace role are stored in the same column.
2. **Workspace notifications reach only the members currently switched into that workspace.**
   `SendNotificationCommandHandler` with `TargetScope.ByTenant` resolves recipients through
   `UserRepository.GetActiveUserIdsByTenantIdsAsync`, which filters on `User.TenantId`, not on
   memberships.
3. **`POST /api/v1/users` creates users with no workspace.** `CreateUserCommandHandler` sets
   `User.TenantId` but never adds a `WorkspaceMembership`. That breaks the Phase 19 rule that
   every user belongs to at least one workspace, and the new user doesn't appear in
   `GET /auth/my-workspaces` or in anyone's "connections".
4. **Switching workspace on one device switches it on every device.** The current workspace is a
   column on `User`, so it's shared by every session.
5. **Admin scope is still the tree everywhere except the Users list.** Roles, activity log,
   notifications, ticket assignment, user create/update/get-by-id and `UserScopeAuthorizer` still
   call `ITenantService.IsSameOrDescendantTenantAsync` / `GetDescendantTenantIdsAsync` against
   `caller.TenantId`, 16 files in total.

Plan.md decided that the target is Notion-style flat workspaces, and that the time to make
breaking changes is now, while there is no production data.

## Goals

- **One organisation model.** A workspace is flat; there is no parent/child tree.
- **Platform role is separate from workspace role.** "SuperAdmin" is a property of the person
  (platform operator), not a role a membership carries.
- **Every scoped query is scoped through `WorkspaceMembership`.** `User.TenantId` and
  `User.RoleId` are removed, not kept as mirrors.
- **The current workspace belongs to the session** (per device), not to the user row.
- **"Tenant" disappears from code, database, API and UI**, renamed in small batches that each
  build and pass tests.

## Non-goals

- Notion-style *content* (pages, blocks, teamspaces, databases). This spec covers only the
  organisation and membership structure.
- A per-workspace policy engine (`notes.md` #18), which stays not scheduled.
- Phase 20 features (branding, API keys, webhooks, impersonation, PlatformSupport). They will be
  built on top of this model afterwards.
- Keeping old `/tenants` routes or the `tenant_id` claim working long-term. There are no external
  API consumers and no production deploy, so the contract changes once, with a short in-repo
  transition window (see Batch R4).

---

## Target model

```
User (identity — global, one per person)
  ├── Email, PasswordHash, profile, Mfa, Notifications …
  ├── IsPlatformAdmin: bool              NEW — replaces "RoleId points at SuperAdmin"
  ├── LastWorkspaceId: Guid?             NEW — login default only, never used for authorization
  ├── (TenantId)                          REMOVED
  └── (RoleId)                            REMOVED

Workspace (was Tenant)                    flat: ParentTenantId / Children REMOVED
  ├── Name, IsActive
  └── Memberships: List<WorkspaceMembership>

WorkspaceMembership                       unchanged shape; becomes the only source of a user's role
  └── UserId, WorkspaceId, RoleId, IsActive, JoinedAt, InvitedByUserId

Role
  ├── WorkspaceId? (was TenantId)         null = system template (Admin, User); set = custom role
  └── Level                               1 = Admin, 2+ = User/custom. Level 0 is RETIRED.

RefreshToken
  └── CurrentWorkspaceId: Guid            NEW — the session's active workspace, carried across rotation

Ticket.WorkspaceId (was TenantId)
ActivityLog.WorkspaceId? (was TenantId)   null = account-level event (login, password change…)
NotificationRecipient: RecipientType.Workspace (was Tenant)
TargetScope.ByWorkspace (was ByTenant)
```

### Decision 1 — Platform admin is a flag on the identity

`User.IsPlatformAdmin` replaces the `SuperAdmin` role (Level 0). The seeded SuperAdmin role row is
deleted; the seeded super user gets `IsPlatformAdmin = true` plus an ordinary `Admin` membership in
"Default Organization".

- A platform admin keeps platform powers in **every** workspace, whatever their membership role.
  That fixes bug 1.
- Platform powers are what `RoleLevel == 0` checks grant today: system-wide user list, every
  workspace, app settings, integrations, changelog write, cross-workspace member management.
  Each `caller.RoleLevel == 0` check becomes `caller.IsPlatformAdmin`. There are 41 of them across
  Application, Infrastructure and Api, so grep for `RoleLevel == 0` and `RoleLevel != 0`.
- `tenants.manage` is removed from `PermissionCatalog`. Creating a workspace is self-service
  (`POST /workspaces`, already built), and the remaining cross-workspace actions are platform-admin
  only. Admins no longer create "branches".
- Granting or revoking platform admin is a platform-admin-only action on the existing
  `PUT /users/{id}`, and is activity-logged.

*Rejected alternative:* keep SuperAdmin as a membership role and treat "has SuperAdmin in any
membership" as platform admin. It keeps platform power tied to whether a particular workspace
still exists, and makes removing a workspace member a way to remove a platform admin by accident.

### Decision 2 — The current workspace lives on the session

- On login, the refresh token's `CurrentWorkspaceId` is set to `User.LastWorkspaceId` if that
  membership is still active and the workspace is active. Otherwise it's the oldest active
  membership.
- `POST /auth/switch-workspace` sets `CurrentWorkspaceId` on the rotated refresh token and on
  `User.LastWorkspaceId`. It **no longer touches** role columns, because there aren't any.
- `/auth/refresh` copies `CurrentWorkspaceId` forward, the same way it already copies `SessionId`.
- The access token carries a `workspace_id` claim (was `tenant_id`). The role claims
  (`role_level`, `permission`) stay as **hints for the UI only**.

Bug 4 is fixed because each device has its own refresh token.

The previous session added and then removed a `RefreshToken.CurrentWorkspaceId` column. That
attempt failed only because `CallerContextService` kept reading `User.RoleId`. With Decision 3
in place, the claim on its own is enough to pick the workspace.

### Decision 3 — `CallerContextService` resolves through the membership on every request

```csharp
public sealed record CallerContext(
    Guid UserId,
    string Email,
    bool IsPlatformAdmin,
    Guid WorkspaceId,                   // was TenantId (nullable) — now always set
    Guid RoleId,                        // the membership's role
    int RoleLevel,                      // the membership's role level
    IReadOnlySet<string> Permissions,   // the membership role's permissions
    Guid? SessionId,
    bool EmailVerified);
```

Load order, on every request (cached per request, as today):

1. Load the user. If not found, deleted or inactive, return 401 (unchanged).
2. Read the `workspace_id` claim and load the `WorkspaceMembership` for (user, workspace),
   including its `Role` and the `Workspace`.
3. If the membership is missing or inactive, or the workspace is inactive, return 401
   `Auth.WorkspaceAccessRevoked`. The frontend already handles 401 by refreshing; the refresh
   handler then falls back to another active membership (the same rule as login). This is how a
   removed member gets moved out immediately, with no wait for the token to expire.
4. Permissions come from the **membership role**. A platform admin gets the platform permission set
   on top of it.

This keeps the existing rule that the database is the source of truth for authorization, so a role
change still takes effect on the very next request.

### Decision 4 — Scoping rules after the change

"Current workspace" means `caller.WorkspaceId`. In every row below, a platform admin bypasses the
workspace limit, as `RoleLevel == 0` does today.

| Area | Today | After |
|---|---|---|
| **Users list** (`GetUsersQuery`) | Connections via membership (non-SuperAdmin); SuperAdmin sees all | Unchanged; `tenantId` filter renamed `workspaceId` |
| **Manage a user's identity** (`PUT/DELETE /users/{id}`, `restore`, `reset-password`, admin avatar) | Admin within own tenant subtree, lower role level | **Platform admin only.** This applies the Phase 19 rule that workspace admins never edit shared identity fields. Workspace admins use `/workspaces/{id}/members/*` instead (already built). |
| **Create user** (`POST /users`) | Admin within subtree; **no membership created** (bug 3) | Platform admin only; request requires `workspaceId` + `roleId`; creates the membership in the same transaction. Normal path for admins stays the invite flow. |
| **Get user by id** | Subtree check | Platform admin, or the target shares an active membership with the caller (same "connections" rule as the list) |
| **Roles: list** | Global roles + roles of tenants in subtree | Global templates + custom roles where `WorkspaceId == caller.WorkspaceId` |
| **Roles: create/update/assign permissions** | Subtree + level checks | Custom role must belong to the caller's current workspace; caller needs `roles.manage` there. Level and "only grant permissions you hold" checks unchanged. System templates editable by platform admin only. |
| **Assignable roles** (`/roles/assignable`) | Hierarchy + membership fallback | Remove. `/workspaces/{id}/assignable-roles` (already built) is the only one. |
| **Activity log** | Own tenant + descendants | Current workspace only. Account-level entries (`WorkspaceId == null`) appear only in the person's own `/account/logs`. |
| **Notifications: send** | Target tenants ⊆ subtree; recipients by `User.TenantId` (bug 2) | Target workspaces: ones where the caller holds `notifications.manage` (platform admin: any). Recipients = **active memberships** of those workspaces. |
| **Tickets** | Created in `caller.TenantId`; assign within subtree | Created in current workspace; visible to its members; assignee must hold an active membership in the ticket's workspace |
| **Workspaces list** (`GET /workspaces`, was `/tenants`) | SuperAdmin: all; others: hierarchy | Platform admin only. Everyone else uses `GET /auth/my-workspaces`. |

`IUserScopeAuthorizer` is reduced to the "connections" check above. `ITenantService`,
`TenantService`, `ITenantRepository.GetHierarchyAsync` and `GET /tenants/{id}/children` are
deleted.

---

## Data migration

There's no production data, but local and staging databases carry real test accounts, so the
migration has to preserve them, not drop and recreate.

One EF migration per behavioural batch (below). The SQL each one needs:

1. **Platform admin backfill:** `UPDATE "Users" SET "IsPlatformAdmin" = true WHERE "RoleId" = <SuperAdmin id>`.
   Any membership whose `RoleId` is SuperAdmin is changed to `Admin`. Then delete the SuperAdmin
   `RolePermissions` rows and the SuperAdmin role (seed `HasData` updated to match).
2. **Last workspace backfill:** `UPDATE "Users" SET "LastWorkspaceId" = "TenantId"`.
3. **Session backfill:** add `RefreshTokens.CurrentWorkspaceId` as nullable, fill it from the
   owning user's `TenantId`. *Revised 2026-11-01:* it stays nullable with `ON DELETE SET NULL`
   (same for `Users.LastWorkspaceId`), so deleting a workspace never deletes or breaks sessions;
   a null value falls back to the login rule on the next refresh.
4. **Flatten the tree:** `UPDATE "Tenants" SET "ParentTenantId" = NULL`, then drop the column and
   its FK. Admins of a parent tenant **do not** get automatic memberships in former branches.
   Before running it, run this report query and add anyone who needs access by hand:
   `SELECT child."Name", parent."Name" FROM "Tenants" child JOIN "Tenants" parent ON child."ParentTenantId" = parent."Id"`.
5. **Fix orphans from bug 3:** create an `Admin` membership in a new "Personal" workspace for any
   user with no membership. This is the same SQL as the Phase 19 backfill, rerun.
6. **Drop** `Users.TenantId` and `Users.RoleId`, but only in the batch after every reader is gone.
7. **Renames** (Batch R1) use `RenameTable` / `RenameColumn` / `RenameIndex`, **never**
   drop-and-add. Review the generated migration by hand: EF sometimes scaffolds a rename as
   drop-and-add, which would wipe data.

`dotnet ef database update` has to be run on every local/staging DB after each batch (standing rule
in Plan.md).

---

## Delivery: three stages, in this order

The order matters. Behaviour changes come first, while the names still match the code everyone
knows. The hierarchy goes next, which deletes code before it would need renaming. The rename comes
last, when it is purely mechanical and the codebase is smaller.

Every batch is a separate commit (or PR into `stage`) that builds, passes `dotnet test` (plus
`npm run build` and `npm run lint` for frontend batches), and runs `api-collection-sync`.
`docs-sync` runs once at the end of each stage.

### Stage A — Behaviour: membership-based scoping (old names kept)

| Batch | Change | Verifies |
|---|---|---|
| **A1** | Add `User.IsPlatformAdmin`, `User.LastWorkspaceId`, `RefreshToken.CurrentWorkspaceId` + backfills 1–3. `CallerContext` gains `IsPlatformAdmin`. Replace every `RoleLevel == 0` with `IsPlatformAdmin`. | Test: SuperAdmin creates a workspace, switches to it, and still lists all workspaces (**bug 1 regression test**) |
| **A2** | `CallerContextService` resolves through the membership on each request (Decision 3). Switch/refresh/login read and write `CurrentWorkspaceId`; access token carries `workspace_id` **and** `tenant_id` (same value) so the frontend keeps working. `SwitchWorkspaceCommandHandler` stops writing `User.TenantId/RoleId`. | Tests: two sessions in different workspaces at once (**bug 4**); a member removed mid-session gets 401 on the next request; a role change applies on the next request |
| **A3** | Rewrite scoping per Decision 4: users (get-by-id, identity writes → platform admin), roles, activity, tickets. Delete `/roles/assignable`. | Update `TenantScopingTests`, `RoleQueryTests`, `RoleManagementTests`, `PermissionDelegationTests`, `ActivityLogScopingTests`, `UserManagementTests`, `AvatarManagementTests` to seed memberships instead of a tree |
| **A4** | Notifications recipients from memberships (**bug 2**). `POST /users` creates a membership (**bug 3**) + orphan backfill 5. | Tests: member not currently switched in still receives a workspace notification; created user appears in `my-workspaces` |
| **A5** | Drop `Users.TenantId` / `Users.RoleId` (backfill 6). The compiler finds any reader that's left. | Invariant test: no user exists without at least one active membership |

### Stage B — Remove the hierarchy

| Batch | Change |
|---|---|
| **B1** | Report query, then flatten + drop `ParentTenantId` (backfill 4). Delete `ITenantService`, `TenantService`, `GetHierarchyAsync`, `GetTenantChildrenQuery`, `CreateTenantCommand` (superseded by `CreateWorkspaceCommand`), `tenants.manage`, and `TenantManagementTests` (move any still-relevant cases into the workspace tests). |
| **B2** | Frontend: remove "Parent Workspace" column/filter/select, "Add Branch Workspace", the branches drawer, `tenantChildren` endpoint; Users create/edit forms pick a workspace from a flat list (platform admin only). |

### Stage C — Rename `Tenant` → `Workspace` (no behaviour change)

Each batch must leave the diff purely mechanical: if a reviewer finds a logic change, it goes in a
separate commit.

| Batch | Scope | Notes |
|---|---|---|
| **R1** Domain + DB | `Tenant` → `Workspace` entity; `TenantId` → `WorkspaceId` on `Role`, `Ticket`, `ActivityLog`; `TenantConfiguration` → `WorkspaceConfiguration`; `DbSet Tenants` → `Workspaces`; enum values `TargetScope.ByTenant`, `RecipientType.Tenant`; `WorkspaceMembership.Workspace`/`WorkspaceInvite.Workspace` types now match their names. One migration of pure renames. | Hand-review the migration (backfill 7). Enum values stored as ints keep their numeric values. |
| **R2** Application | `ITenantRepository` → `IWorkspaceRepository`, `Features/Tenants` merged into `Features/Workspaces`, query/command properties, log message templates, `activityLogService.LogAsync(tenantId:)` parameter. Error codes `Tenants.*` → `Workspaces.*`, `Users.TenantRequired` → `Users.WorkspaceRequired`, etc. | Error codes are part of the contract, so list every one that changes in the commit message for the frontend batch. |
| **R3** API surface | `TenantsController` merged into `WorkspacesController`. Routes `/tenants/{id}/*` → `/workspaces/{id}/*`. JSON `tenantId` → `workspaceId`. Query param `tenantId` → `workspaceId`. During this batch the controller carries **both** `[Route]` attributes, so the frontend can move separately. | Bruno folder `tenants/` folded into `workspaces/`; Postman regenerated (it has drifted since Phase 19, see Plan.md). |
| **R4** Frontend API layer | `endpoint.config.ts` routes, `tenantApi.ts` → `workspaceApi.ts`, `ITenant` → `IWorkspace`, `mock/tenantsData.ts`, `AuthProvider` reads `workspace_id`. | After this, remove the old `[Route]` attributes and the `tenant_id` claim (backend). |
| **R5** Frontend features | users (forms, `RoleTenantSection`/`CreateRoleTenantSection`), roles, notifications compose/sent, activity-log filters, workspaces, workspace-switcher. Around 50 files. Split into two commits if the diff gets too big to review. | `grep -ri tenant src` returns nothing except the changelog/history. |
| **R6** Tests + docs | Test file and class names (`TenantScopingTests` → `WorkspaceScopingTests`…), `CLAUDE.md` (domain model, endpoint table, scoping rules, roadmap), `README.md`, Plan.md Phase 19 marked ✅. | Final `grep -rni tenant --include=*.cs` should hit only migration history. |

Tooling: the rename is safest with the C# language server's rename refactoring (Rider/VS, or
`LSP` from Claude Code), one symbol at a time, followed by `dotnet build`. Leave text-based
find/replace for strings, routes and log templates only, reviewed in the diff.

---

## Testing strategy

- **Before A1:** record a baseline. Run the full suite and note the two known unrelated failures
  (`AccountBillingTests`, `AccountNotificationsTests`), so new failures aren't mistaken for them.
- **New tests**, one per numbered bug above, plus:
  - one identity, two memberships with different roles, permissions differ per workspace
  - platform admin powers survive switching into a workspace where they're a plain `User`
  - workspace deactivation kicks out an active session on its next request
  - a removed role/permission takes effect on the next request (existing guarantee, re-proved)
  - a custom role in workspace A is invisible and unassignable in workspace B
- **Live check after A2 and after R4**, in the browser with two real accounts, the same way
  Phase 19 found its bugs: switch workspace, reload, open on a second device, remove a member while
  they're signed in.

## Risks

| Risk | Mitigation |
|---|---|
| Per-request membership lookup adds a query to every authenticated call | It replaces the existing user+role load, which is still one query with includes, cached per request. The lookup hits the existing unique index on `(UserId, WorkspaceId)`. Measure in A2. |
| A dropped branch loses its admins' access | Report query in B1, run before the migration; access is restored by hand with invites |
| EF scaffolds a rename as drop+add and wipes data | Hand-review every R1 migration; run it against a copy of the dev DB first |
| Frontend and backend drift during the contract change | Dual routes and dual claim from A2 to R4; Bruno collection updated in the same batch as the backend |
| Rename diff hides a logic change | Stage C is purely mechanical; any logic change goes in its own commit |

## Open questions

1. **Can workspace admins create custom roles?** This spec assumes yes (scoped to their
   workspace). The alternative is system templates only (Admin/User), which is simpler and closer
   to Notion.
2. **Should a platform admin need a membership to *see inside* a workspace** (tickets, activity),
   or see everything automatically? This spec keeps today's behaviour (sees everything).
   Phase 20's PlatformSupport design suggests audited access instead; decide before Phase 20.
3. **What happens to a workspace whose last Admin is deactivated?** The current cascade suspends
   it. Keep that behaviour, or promote the oldest member?
