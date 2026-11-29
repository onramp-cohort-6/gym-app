# 04b — Backend: Stage A (A3–A5) review fixes

**Repo:** `D:\Work\Projects\starter\dotnet-backend-starter` · **Session:** SAME session as step 04
(you already have the context).
**Plan:** `starter-workspace/docs/workspace-migration.md` §3.3, §4.1, §4.3
**Read first:** `CLAUDE.md` ("Workspace scoping rules", "Known Patterns to Preserve");
`.claude/skills/git-chunk-commits/SKILL.md` (no-attribution rule).

The architect reviewed `ws/stage-a-2` at `e891f9f`. Build and tests are green (437/437) and most of
the work is right. These five items must be fixed before it can merge.

## Setup

Stay on your branch:

```bash
git fetch && git switch ws/stage-a-2 && git pull --ff-only
```

## Rules

- Allowed: `Core.Application/`, `Core.Infrastructure/` (incl. one migration file edit, item 3),
  `Core.Test/`, `bruno/`, `postman/` if a response shape changes.
- Forbidden: `Core.Api/` controllers (no route changes), `.claude/`, `starter-workspace/`, anything
  Stage B (tenant tree, `CreateTenant`, `GetTenantChildren`, `tenants.manage`).
- Migration: **no new migration.** Item 3 edits only the `Down` of the existing
  `20261101114438_DropLegacyUserRoleAndTenantColumns`.
- Commits: conventional, one per item, **no AI attribution of any kind** — no `Co-Authored-By`,
  no "Generated with", no mention of Devin/Claude/AI. Your tool may add these automatically: turn
  that off or strip them before each commit.
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **Users list/detail leak other workspaces to non-platform callers** —
   `Core.Infrastructure/Persistence/Repositories/UserQueryRepository.cs` (`ToRowsAsync`) and its
   callers `GetUsersQueryHandler`, `GetUserByIdQueryHandler`.
   *Wrong today:* for a non-platform caller, when the listed user isn't a member of the caller's
   current workspace, the row falls back to the user's **oldest** membership — which can be a
   workspace the caller doesn't belong to (e.g. the user's Personal workspace). The response then
   exposes that workspace's id and the user's role there. The "hide users at or above my level"
   filter also compares levels from two different workspaces.
   *Fix:*
   - For a **non-platform** caller, the candidate memberships are only those in workspaces where
     the **caller** holds an active membership. Choose in this order: the request's `tenantId`
     filter → the caller's current workspace → the shared workspace with the oldest membership of
     the listed user. Never return a workspace the caller isn't in.
   - The level filter compares the listed user's level in the chosen workspace with the
     **caller's level in that same workspace** (hide when `user level <= caller level`, as today).
   - Platform admins keep §4.1's order (filter → caller's current → oldest active).
   - `GetUserById` uses the same rule.
   - Do it with the existing batched query (no N+1): load the caller's active workspace ids once.
   *Tests* (`UserQueryTests`):
   - Caller Admin in A, plain User in B, session in A. Target U is Admin in B and has a Personal
     workspace P. `GetUsers` with no filter → U's row has `tenantId = B`, `roleLevel = 1` and never
     `P`. `GetUserById(U)` → same.
   - Same setup: U is hidden when U's level in B <= caller's level in B, and visible when higher.
   - Platform admin, same U, session in a workspace U isn't in → row is U's oldest active
     membership (unchanged behaviour).

2. **Changing a role through `PUT /users/{id}` can leave a workspace with no Admin** —
   `UpdateUserCommandHandler`.
   *Wrong today:* `UpdateWorkspaceMemberRoleCommandHandler` refuses to demote a workspace's only
   Admin, but the platform-admin path in `UpdateUser` sets `membership.RoleId` without that check.
   *Fix:* apply the same rule — when the target is currently an active Admin (level ≤ 1) in that
   workspace, the new role's level is > 1, and no other active Admin remains, return
   `Error.Conflict("Workspace.SoleAdmin", "This is the workspace's only admin — promote someone else to Admin first.")`
   (409). Share the rule with `UpdateWorkspaceMemberRoleCommandHandler` (a small helper or
   repository method) rather than copying it.
   Also make the membership change and the user field changes one `SaveChanges` (today the
   membership is saved separately before the user).
   *Test* (`UserManagementTests`): platform admin demotes a workspace's sole Admin via `UpdateUser`
   → `IsSuccess == false`, `Error.Code == "Workspace.SoleAdmin"`, membership role unchanged in DB.

3. **`DropLegacyUserRoleAndTenantColumns.Down` cannot run** —
   `Core.Infrastructure/Persistence/Migrations/20261101114438_DropLegacyUserRoleAndTenantColumns.cs`.
   *Wrong today:* `Down` re-adds `Users.RoleId` as NOT NULL with default
   `00000000-0000-0000-0000-000000000000` — the SuperAdmin role deleted in A1 — so adding the FK
   fails on any database with users, and the mirrors come back empty.
   *Fix:* in `Down`, add both columns **nullable**, then backfill with SQL from memberships:
   `TenantId` = the user's `LastWorkspaceId` if they have an active membership there, else their
   oldest active membership's workspace; `RoleId` = that membership's role; any user still null
   gets `RoleId = '00000000-0000-0000-0000-000000000001'` (Admin). Then make `RoleId` NOT NULL,
   create the indexes and FKs. Keep `Up` unchanged.
   *Verify by hand* (report the output): on a scratch database (set
   `ConnectionStrings__CoreDb` to a new database name, never the shared dev DB), run
   `dotnet ef database update` → `dotnet ef database update 20261101112800_BackfillOrphanMemberships`
   → `dotnet ef database update`, all with both project flags, then drop the scratch database.

4. **A role's workspace can be changed after creation** — `UpdateRoleCommandHandler`.
   *Wrong today:* `role.TenantId = request.TenantId` lets a platform admin turn the global Admin or
   User role into one workspace's role, which silently breaks every membership in other workspaces
   that uses it.
   *Fix:* a role's `TenantId` is fixed at creation. If `request.TenantId` differs from
   `role.TenantId`, return `Error.Validation("Roles.TenantImmutable", "A role's workspace can't be changed.")`
   (422). Don't assign `role.TenantId` on update.
   *Test* (`RoleManagementTests`): platform admin updates the global User role with a `tenantId` →
   422 `Roles.TenantImmutable`, role still global.

5. **Remove AI attribution from the branch history** — commits `47526f9` (A3) and `94441d6` (A4)
   end with `Generated with [Devin]…` and `Co-Authored-By: Devin …`.
   Do this **last**, after items 1–4 are committed:
   ```bash
   git filter-branch -f --msg-filter "grep -v -i -E '^(co-authored-by:|generated with)'" origin/stage..HEAD
   git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
   git push --force-with-lease origin ws/stage-a-2
   ```
   Only this branch's own commits are rewritten; `stage` is untouched.

## Verify

```bash
dotnet build
dotnet test                       # all green; report the counts
dotnet ef migrations list --project Core.Infrastructure --startup-project Core.Api
```

Plus item 3's round trip on a scratch database.

## Report

- Per item: done / partial / skipped — commit hash (after the rewrite) — one line.
- Item 3: the three `database update` outputs (last lines) and confirmation the scratch DB was dropped.
- Test counts before/after.
- Contract changes vs. step 04's report (expected: new error codes `Workspace.SoleAdmin` on
  `PUT /users/{id}` and `Roles.TenantImmutable` on `PUT /roles/{id}`; `UserResponse` shape
  unchanged, only which workspace fills `tenantId/roleId/roleLevel`).
- Output of the attribution grep (must be empty).
- Manual checks for the owner: (1) log in as a workspace Admin who shares one workspace with a user
  whose Personal workspace is different; open Users → the row shows the shared workspace.
- Deviations and open questions.
