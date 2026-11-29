# Workspace migration — plan

Identical in both repos. Prompts cite sections as `§n.m`. Full reasoning, ERDs and data-migration
SQL: backend `docs/superpowers/specs/2026-10-25-workspace-migration-design.md` ("the spec") and
`docs/workspace-migration-guide.html`. When this file and the code disagree, the code wins —
update this file.

---

## §1 Target model

- **§1.1 Identity** — `User`: one per person (email, password, MFA, profile). Only the person, or a
  platform admin, edits it.
- **§1.2 Membership** — `WorkspaceMembership(UserId, WorkspaceId, RoleId, IsActive, JoinedAt,
  InvitedByUserId)`: the only source of a user's role. One per person per workspace.
- **§1.3 Platform admin** — `User.IsPlatformAdmin`. Independent of memberships; bypasses workspace
  scope. Role level 0 / the SuperAdmin role are retired. A platform admin's identity can only be
  changed by another platform admin.
- **§1.4 Session workspace** — `RefreshToken.CurrentWorkspaceId` (nullable, ON DELETE SET NULL) →
  `workspace_id` claim → `CallerContext.TenantId`. Per device. Login/refresh fallback:
  `User.LastWorkspaceId` if usable, else oldest active membership, else 401/403.
- **§1.5 Flat workspaces** — no parent/child tree (removed in §5).
- **§1.6 Names** — `Tenant` becomes `Workspace` everywhere in §8; until then code and wire keep
  tenant names.

## §2 Where it stands (2026-11-01)

- **§2.1 Merged on `stage`:** A1 (`IsPlatformAdmin`, `LastWorkspaceId`, `CurrentWorkspaceId`,
  SuperAdmin role removed, migration `20261101101141_AddPlatformAdminAndSessionWorkspace`), A2
  (caller context and tokens from the membership), frontend prep (platform_admin claim, no branch
  UI, workspace-scoped role picker). Backend 440/440 tests.
- **§2.2 Also merged:** A3–A5 + review fixes (step 04/04b, backend 1dbb45c, 442 tests), frontend
  internal rename (step 05, frontend f942cd6).
- **§2.3 Also merged:** user detail follows the list's visibility rule (step 11, backend f2a0a18,
  448 tests).
- **§2.4 Also merged:** Stage B (step 06, backend 33854f7, 440 tests) and the frontend Stage A screens (step 07, frontend eb60d6f).
- **§2.5 Also merged:** Stage C rename (step 08 backend 0f2cc2d, 467 tests; step 09 frontend 34a3b11).
- **§2.6 Also merged:** step 10 (backend c62505b, 466 tests) — Phase 19 complete.
- **§2.7 Next:** Phase 9 (staging) is code-ready (backend e1aa45e); the hub path fix is a4de1d4. Waiting on the owner's server.

## §3 Stage A — scoping through memberships

- **§3.1 A1** ✅ platform admin flag + session columns.
- **§3.2 A2** ✅ `CallerContextService` resolves (user, `workspace_id`) membership every request;
  401 `Auth.WorkspaceAccessRevoked` when gone/inactive.
- **§3.3 A3** — every remaining check through memberships:

  | Area | Rule |
  |---|---|
  | Identity writes (`PUT/DELETE /users/{id}`, restore, reset-password, avatar for others) | Platform admin only → else 403 `Users.PlatformAdminOnly` |
  | `GET /users/{id}` | Platform admin, self, or target shares an active membership with caller → else 403 `Users.OutOfScope`. **Step 11:** also 403 when the target's level in the shared workspace is at or above the caller's there (same rule as the list) |
  | `GET /users` | Connections (shares a membership); platform admin sees all |
  | Roles | Global templates + custom roles of the session workspace; global roles platform-admin only; `GET /roles/assignable` removed |
  | Activity log | Session workspace only; other workspace filter → 403 `Activity.OutOfScope` |
  | Tickets | Session workspace; assignee must be an active member → 403 `Tickets.AssigneeNotMember` |
  | `GET /tenants` | Platform admin: all; others: workspaces they're an active member of |

- **§3.4 A4** — notifications: `ByTenant` recipients = active members; non-platform senders limited
  to their session workspace and its members. `POST /users`: platform admin only, requires
  `tenantId` + `roleId`, creates the membership. Orphan backfill migration (every user ≥ 1
  membership).
- **§3.5 A5** — drop `Users.TenantId`, `Users.RoleId` and navigations; remove all
  `TODO(A5)` mirror writes.

## §4 Wave 2 contract decisions (owner-visible API)

- **§4.1** `UserResponse` keeps `tenantId`, `roleId`, `roleLevel`, filled from a membership: the
  request's `tenantId` filter → else caller's session workspace (if the user is a member) → else
  the user's oldest active membership. Adds `isPlatformAdmin: boolean`, `workspaceCount: number`.
  **Refined in 04b:** for a non-platform caller, only workspaces the caller is also an active member
  of are candidates (never expose a workspace the caller isn't in), and the "hide users at or above
  my level" filter compares levels within that same workspace.
- **§4.2** `GET /tenants` as in §3.3 (not 403 for members — the Users filter uses it).
- **§4.3** `PUT /users/{id}` with `roleId` + `tenantId` (platform admin) changes that user's role in
  an existing membership; not a member → 422 `Users.NotAMember`. Never moves users.
- **§4.4** Notification targeting as in §3.4.
- **§4.5** Identity writes platform-admin only (`UserScopeAuthorizer` is the single gate).

## §5 Stage B — remove the tenant tree (step 06 backend)

- **§5.1 Pre-check** — run the spec's report query (workspaces with a parent) on the dev DB and
  show the owner before writing the migration.
- **§5.2 Migration** — set `ParentTenantId` NULL, drop column + FK; remove `tenants.manage` from
  `PermissionCatalog` and seed (GUID `…0601` never reused).
- **§5.3 Code removal** — `Tenant.ParentTenant/Children`, `ITenantService`/`TenantService`,
  `ITenantRepository.GetHierarchyAsync`, `GetTenantChildrenQuery` + `GET /tenants/{id}/children`,
  `CreateTenantCommand` + `POST /tenants` (→ `POST /workspaces`), `parentTenantId` in responses,
  `TenantManagementTests` (fold what still applies).
- **§5.4 Frontend counterpart** — already done in step 03 (branch UI removed). Step 07 switches the
  Super Admin "create workspace" call from `POST /tenants` to `POST /workspaces`.

## §6 Defaults for the spec's open questions (pending owner confirmation, Q1)

- **§6.1** Workspace admins may create custom roles scoped to their workspace.
- **§6.2** A platform admin sees inside every workspace (no audited-access gate yet; Phase 20
  item 7 may change this).
- **§6.3** Deactivating a workspace's last Admin suspends the workspace.

## §7 Frontend Stage A screens (step 07, written from 04's shipped contract)

- **§7.1** Identity actions (edit, delete, restore, reset password, avatar) shown only to
  `super_admin`; workspace admins are pointed to the members drawer.
- **§7.2** Create user: platform admin only; workspace required, role from that workspace's
  assignable roles.
- **§7.3** Platform-admin badge in the users list (`isPlatformAdmin`). No toggle: `PUT /users` has no
  `isPlatformAdmin` field in the shipped contract — granting platform admin needs a backend item
  first if wanted.
- **§7.4** `Auth.WorkspaceAccessRevoked`: after the automatic refresh, reload the switcher and toast
  "You no longer have access to <old>. Switched to <new>." No loop.
- **§7.5** Remove the transitional `role_level === 0` fallbacks; remove the "No workspace" option
  from the user edit form.
- **§7.6** Super Admin console creates workspaces via `POST /workspaces` (needs §5 merged first —
  otherwise keep `POST /tenants`).
- **§7.7** User edit form: send `roleId` + `tenantId` only when the role was actually changed (since
  04, any `PUT /users/{id}` carrying the pair edits that membership, and the pair without a
  workspace is 422 `Users.RoleTenantPairRequired`). Create form: workspace required (backend 422
  `Users.TenantRequired`).
- **§7.8** Pre-existing notification bugs found in step 05 (fix in 07): compose sends `type`/`scope`
  as strings but the backend takes numbers (400 today); sent rows return them as numbers, so the
  sent table's label maps render blank; sent detail returns `totalRecipients` but the frontend
  reads `recipientCount`.

## §8 Stage C — rename (steps 08 backend, 09 frontend)

- **§8.1 R1** domain + DB: `Tenant`→`Workspace`, `TenantId`→`WorkspaceId` on Role/Ticket/ActivityLog,
  enum members `ByWorkspace`/`RecipientType.Workspace` (numbers unchanged). Rename-only migration.
- **§8.2 R2** application: repositories, features, error codes (`Tenants.*`→`Workspaces.*`).
- **§8.3 R3** API: `/tenants/*`→`/workspaces/*` with old routes kept until §9; JSON/query
  `tenantId`→`workspaceId`; keep `tenant_id` claim until §9.
- **§8.4 Frontend (09)** — only API layer mappers, `endpoint.config.ts`, AuthProvider claim, error
  codes. Merges together with 08.

## §9 Finish (step 10)

- **§9.1** ✅ Remove old `/tenants` routes and `tenant_id` claim (step 10).
- **§9.2** ✅ Rename test classes (R6); `grep -rni tenant` only in migration history and tests that assert the old names are gone (step 10).
- **§9.3** ✅ `docs-sync` + `api-collection-sync` (README, CLAUDE.md incl. File Storage = Cloudflare;
  Bruno + Postman). Plan.md Phase 19 ✅.

## §10 Contract reference (as shipped; update after each merge)

- **§10.1 Token claims** — `sub`, `email`, `jti`, `sid`, `workspace_id`, `tenant_id` removed in step 10 (was the same value; unused by the frontend since 09; until
  §9), `role_level` (membership level, never 0), `permission` ×N (all for platform admins),
  `platform_admin: "true"` only for platform admins.
- **§10.2 Error codes so far**

  | Code | Status | Where |
  |---|---|---|
  | `Auth.WorkspaceAccessRevoked` | 401 | any request whose session membership/workspace is gone |
  | `Auth.NoUsableWorkspace` | 401 refresh / 403 login | user has no active membership |
  | `Auth.WorkspaceDeactivated` | 403 | login when all memberships' workspaces are suspended |
  | `Auth.NoMembership` | 403 | switch-workspace to a workspace you're not in |
  | `Users.PlatformAdminOnly` | 403 | (04) identity writes, `POST /users` — replaces A1's `Users.PlatformAdminProtected` |
  | `Users.OutOfScope` / `Activity.OutOfScope` / `Notifications.OutOfScope` | 403 | (04) |
  | `Tickets.AssigneeNotMember` | 403 | (04) |
  | ~~`Users.WorkspaceRequired`~~ | — | removed in step 10 (was unreachable); a missing `workspaceId` on `POST /users` is 422 `Validation.Failed` naming `WorkspaceId` |
  | `Users.RoleWorkspacePairRequired` | 422 | (04, renamed in 08) `PUT /users` with only one of `roleId`/`workspaceId` |
  | `Users.NotAMember` | 422 | (04) `PUT /users` role change in a workspace the user isn't in |
  | `Workspace.SoleAdmin` | 409 | member-role change and (04b) `PUT /users` demoting a workspace's only Admin |
  | `Roles.WorkspaceImmutable` | 422 | (04b, renamed in 08) `PUT /roles/{id}` changing a role's workspace |
  | `Users.RoleWorkspaceMismatch` / `Roles.WorkspaceRequired` | 422 | renamed in 08 from `Users.RoleTenantMismatch` / `Roles.TenantRequired` |

  Status of each row: (04)/(04b) = on `stage` since 1dbb45c; the renames since 0f2cc2d.

- **§10.2a Routes and fields (since 08/09)** — `/api/v1/workspaces/*`; `workspaceId` in query, bodies and rows; `targeting.workspaceIds`; activity `entityType` `"Workspace"`. `/api/v1/tenants/*` removed in step 10.

- **§10.3 Wire format** — camelCase; enums as numbers; `DateTimeOffset` = `ddMMyyyy HH:mm:ss` UTC.

## §11 Verify (every step)

- Backend: `dotnet build`, `dotnet test` (all green; baseline 466 on stage (after 10)), migrations list
  linear, `arch-audit` Rules 17–18.
- Frontend: `npm ci`, `npx tsc --noEmit -p tsconfig.json`, `npm run build`, eslint on changed files
  vs `origin/stage`, `api-client-sync` against the backend revision targeted.
