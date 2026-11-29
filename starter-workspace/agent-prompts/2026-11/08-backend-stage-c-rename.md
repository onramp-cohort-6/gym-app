# 08 — Backend: Stage C, rename Tenant → Workspace (R1–R3)

**Repo:** `D:\Work\Projects\starter\dotnet-backend-starter` · **Session:** NEW session
**Plan:** `starter-workspace/docs/workspace-migration.md` §1.6, §8.1–§8.3 (and §10 for today's
contract)
**Read first:** `CLAUDE.md` (all of it); spec
`docs/superpowers/specs/2026-10-25-workspace-migration-design.md`, sections "Stage C" and
"Data migration" item 7; `.claude/skills/git-chunk-commits/SKILL.md` (commit rules).

Stages A and B are merged: access goes through `WorkspaceMembership`, and workspaces are flat.
What's left is the name. The code still calls a workspace a `Tenant` in ~1,200 places. This step
renames it in the domain, the database, the application layer and the API.

**This is a mechanical rename. No behaviour change.** If you find something that looks like a bug,
don't fix it here: note it under "Deviations and open questions" in your report.

Not in this step (step 10 does them): removing the old `/api/v1/tenants` routes, removing the
`tenant_id` claim, renaming test classes/files (`TenantScopingTests` etc.), and the final
`grep -rni tenant` sweep. Don't do them early.

## Setup

Work in your **own worktree**, not the owner's main checkout (it's on another branch with
uncommitted files you must not touch):

```bash
git -C D:/Work/Projects/starter/dotnet-backend-starter fetch origin
git -C D:/Work/Projects/starter/dotnet-backend-starter worktree add -b ws/stage-c-backend D:/Work/Projects/starter/dotnet-backend-08 origin/stage
cd D:/Work/Projects/starter/dotnet-backend-08
```

## Rules

- Allowed: `Core.Domain/`, `Core.Application/`, `Core.Infrastructure/` (incl. **one** new
  migration), `Core.Api/`, `Core.Test/` (only what the rename forces, plus the new tests below),
  `bruno/`, `postman/`, `README.md`, `CLAUDE.md`, `Plan.md`.
- Forbidden: `.claude/`, `starter-workspace/`, the frontend repo, any logic change, removing the
  `tenant_id` claim or the old `/tenants` routes, renaming test classes/files.
- **Database:** never run `dotnet ef database update` against the shared dev DB `starter-db`. The
  owner applies the migration there after the merge. Use only scratch databases (see Verify).
- Use the C# rename refactoring (IDE or the `LSP` tool), one symbol at a time, then `dotnet build`.
  Text find/replace only for strings: routes, log templates, error codes, messages, comments.
- Commits: conventional, **each one builds and passes `dotnet test`**, **no AI attribution of any
  kind** (no `Co-Authored-By`, no "Generated with", no mention of Devin/Claude/AI). Your tool may
  add these by itself — strip them before each commit and check with the grep in "Verify".
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **R1 — Domain and database.** One commit, including the migration.
   - `Tenant` → `Workspace` (entity, file name). `TenantConfiguration` → `WorkspaceConfiguration`,
     `ToTable("Workspaces")`. `DbSet<Tenant> Tenants` → `DbSet<Workspace> Workspaces` (and
     `IApplicationDbContext`).
   - `TenantId` → `WorkspaceId` and `Tenant` navigation → `Workspace` on `Role`, `Ticket`,
     `ActivityLog`. `WorkspaceMembership.Workspace`, `WorkspaceInvite.Workspace`,
     `User.LastWorkspace`, `RefreshToken.CurrentWorkspace` keep their names; only the type changes.
   - Enum members: `TargetScope.ByTenant` → `ByWorkspace`, `RecipientType.Tenant` → `Workspace`.
     **Numeric values unchanged** (stored and sent as numbers).
   - Seed: the "Default Organization" workspace keeps its GUID `…0010`. Rename the seed variable
     names only.
   - Migration `RenameTenantToWorkspace`
     (`dotnet ef migrations add RenameTenantToWorkspace --project Core.Infrastructure --startup-project Core.Api`).
     Read the generated file line by line. **Allowed operations only:** `RenameTable`,
     `RenameColumn`, `RenameIndex`, `DropForeignKey`/`AddForeignKey` and
     `DropPrimaryKey`/`AddPrimaryKey` (constraint renames), plus one hand-written statement:
     `UPDATE "activity_logs" SET "EntityType" = 'Workspace' WHERE "EntityType" = 'Tenant';`
     (check the real column name in `ActivityLogConfiguration`)
     (and the reverse in `Down`) — see item 2. **Forbidden:** `DropTable`, `CreateTable`,
     `DropColumn`, `AddColumn`, `AlterColumn`, `InsertData`, `DeleteData`, `UpdateData`. EF often
     scaffolds a rename as drop-and-add or the seed row as delete-and-insert; rewrite those by hand
     as renames. `Down` must be the exact reverse.
   - Expected renames (from the current snapshot): table `Tenants` → `Workspaces` (+ `PK_Tenants`);
     column `TenantId` → `WorkspaceId` on `Roles`, `Tickets`, `activity_logs`; indexes
     `IX_Roles_TenantId`, `IX_Roles_Name_TenantId`, `IX_Tickets_TenantId_AssigneeUserId`,
     `IX_Tickets_TenantId_CreatedByUserId`, `IX_activity_logs_TenantId_CreatedAt`; foreign keys
     `FK_Roles_Tenants_TenantId`, `FK_Users_Tenants_LastWorkspaceId`,
     `FK_RefreshTokens_Tenants_CurrentWorkspaceId`, `FK_WorkspaceMemberships_Tenants_WorkspaceId`,
     `FK_WorkspaceInvites_Tenants_WorkspaceId`. Foreign keys keep their `ON DELETE` behaviour. List
     every operation in your report.

2. **R2 — Application layer.** One or two commits.
   - `ITenantRepository`/`TenantRepository` → `IWorkspaceRepository`/`WorkspaceRepository` (+ DI).
   - `Features/Tenants/Queries/GetTenants` → `Features/Workspaces/Queries/GetWorkspaces`
     (`GetWorkspacesQuery`, `WorkspaceResponse`; same fields: `id`, `name`, `isActive`, `admins`).
     Delete the empty `Features/Tenants` folder.
   - `CallerContext.TenantId` → `WorkspaceId`; `ICurrentUserService` and `ActivityLogService.LogAsync`
     parameter `tenantId:` → `workspaceId:`; every command/query/response property named
     `TenantId`/`TenantIds` → `WorkspaceId`/`WorkspaceIds` (full list under "Contract changes").
   - Log message templates: `TenantId={TenantId}` → `WorkspaceId={WorkspaceId}`.
     `UserContextEnrichmentMiddleware` and the Serilog enricher in `Program.cs` push a
     `WorkspaceId` property read from the `workspace_id` claim (not `tenant_id`).
   - Activity log entries for workspaces: `entityType: "Tenant"` → `"Workspace"` in
     Create/Update/DeleteWorkspace handlers (old rows are updated by the migration in item 1).
   - Error codes and messages — exactly these renames, nothing else:

     | Old | New |
     |---|---|
     | `Users.TenantRequired` | `Users.WorkspaceRequired` |
     | `Users.RoleTenantPairRequired` | `Users.RoleWorkspacePairRequired` |
     | `Users.RoleTenantMismatch` | `Users.RoleWorkspaceMismatch` |
     | `Roles.TenantRequired` | `Roles.WorkspaceRequired` |
     | `Roles.TenantImmutable` | `Roles.WorkspaceImmutable` |

     Status codes stay the same. Error *messages* that say "tenant" say "workspace" (e.g.
     "Tenant is out of scope." → "Workspace is out of scope."). If you find another code
     containing `Tenant`, stop and report it instead of renaming it.

3. **R3 — API surface.** One commit.
   - Merge `TenantsController` into `WorkspacesController`. New routes under `/api/v1/workspaces`:
     `GET /` (list, policy `users.read` as today), `PUT /{workspaceId}`, `DELETE /{workspaceId}`,
     `POST /{workspaceId}/leave`, `GET|POST /{workspaceId}/members`,
     `PUT|DELETE /{workspaceId}/members/{userId}`, `GET /{workspaceId}/assignable-roles`,
     `POST /{workspaceId}/invites`. `POST /` (create) is unchanged.
   - **Old routes stay as aliases until step 10**: exactly the `/api/v1/tenants/*` routes that exist
     on `stage` today (the ten listed above minus create), same policies, same handlers. Use
     action-level `[Route]`/`[HttpX]` attributes or a thin legacy controller — your choice — but do
     **not** use a second class-level `[Route("api/v1/tenants")]` on `WorkspacesController`: that
     would bring back `POST /api/v1/tenants`, which step 06 removed. Hide the aliases from OpenAPI
     (`[ApiExplorerSettings(IgnoreApi = true)]`) and mark them with `// TODO(step 10): remove`.
   - Query parameters: `GET /api/v1/users?tenantId=` → `?workspaceId=`; same for the three
     `GET /api/v1/activity*` endpoints. No alias for the old query name.
   - Leave the `tenant_id` claim in `JwtTokenProvider` as it is (step 10 removes it).

4. **Tests.**
   - Fix what the rename breaks; don't rename test classes or files. Baseline on `stage`: **440**.
   - New tests:
     - Every new `/api/v1/workspaces/...` route answers like its old alias (at least list, members,
       update) — through the HTTP pipeline if the suite has a `WebApplicationFactory`, otherwise
       assert the route templates via the controller attributes.
     - `POST /api/v1/tenants` still does not exist (404/405).
     - `UserResponse`, `RoleResponse`, `ActivityLogRowResponse` serialize `workspaceId` and have no
       `tenantId` property.
     - `GET /api/v1/users?workspaceId=` filters exactly like `?tenantId=` did.
     - The five renamed error codes are returned where the old ones were.
     - `TargetScope.ByWorkspace == 1` and `RecipientType.Workspace == 1`.

5. **Docs and collections** (one commit).
   - `docs-sync` skill: `CLAUDE.md` and `README.md` — domain model (`Workspace`, `WorkspaceId`),
     endpoint table (`/api/v1/workspaces/*`, note the `/tenants` aliases until step 10), error
     codes, scoping wording.
   - `api-collection-sync` skill: fold `bruno/tenants/` into `bruno/workspaces/` with the new routes
     and `workspaceId` fields; regenerate the Postman collection.
   - `Plan.md`: Phase 19 finishing pass — mark Stage C R1–R3 done with a dated line.

## Contract changes (for the frontend step 09 — must match exactly)

- **Routes:** `/api/v1/workspaces/*` as in item 3. `/api/v1/tenants/*` still answers until step 10.
- **Query:** `workspaceId` replaces `tenantId` on `GET /users` and `GET /activity*`.
- **Request bodies:** `tenantId` → `workspaceId` in `POST /users`, `PUT /users/{id}`,
  `POST /roles`, `PUT /roles/{id}`; `targeting.tenantIds` → `targeting.workspaceIds` in
  `POST /notifications/send`.
- **Responses:** `tenantId` → `workspaceId` in `UserResponse` (users list and detail),
  `RoleResponse`, `ActivityLogRowResponse`. `GET /workspaces` items keep their fields.
- **Validation errors (422):** property keys follow the new names (`WorkspaceId`, `WorkspaceIds`).
- **Error codes:** the five renames in item 2.
- **Activity log:** `entityType` `"Tenant"` → `"Workspace"` (stored rows updated).
- **Unchanged:** enum numbers, claims (`workspace_id` and `tenant_id` both still sent), status codes.

If the code needs any other wire change, stop and report it before making it.

## Verify

```bash
dotnet build
dotnet test                                    # all green; baseline on stage is 440
dotnet ef migrations list --project Core.Infrastructure --startup-project Core.Api   # linear, ends at RenameTenantToWorkspace
git grep -n -i tenant -- 'Core.*' ':!**/Migrations/**' ':!Core.Test/**'   # only: the /tenants aliases, the tenant_id claim, comments explaining them
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
git diff --name-only origin/stage...HEAD | grep -E '^(\.claude|starter-workspace)/'   # must print nothing
```

**Scratch data check** (never on `starter-db`). Set `ConnectionStrings__CoreDb` to the dev
connection string with `Database=starter_08`, then with both project flags:
1. `dotnet ef database update RemoveTenantHierarchy`.
2. With `psql`, insert probe rows: a workspace `RenameProbe`, a custom role in it, a ticket in it,
   an activity row with `"EntityType" = 'Tenant'` for it. Record row counts of `Tenants`, `Roles`,
   `Tickets`, `activity_logs`, `WorkspaceMemberships`.
3. `dotnet ef database update` → the probe rows are all still there under the new names
   (`Workspaces`, `WorkspaceId`), counts identical, the activity row says `'Workspace'`.
4. `dotnet ef database update RemoveTenantHierarchy` (Down) → same checks under the old names.
5. `dotnet ef database update` again. Then drop `starter_08`.

Run the `arch-audit` skill on the changed files; Rules 17–18 must pass.

## Report

- Per item 1–5: done / partial / skipped — commit hash — one line.
- Migration: every operation in `Up` (and confirm `Down` is the reverse); the scratch data check
  outputs (counts before/after at steps 2, 3, 4); scratch DB dropped yes/no.
- Tests: baseline vs final counts; new tests by name.
- Contract as shipped: confirm each line of "Contract changes", and list anything different.
- Output of every Verify command (the tenant grep in full).
- Any logic change you were tempted to make, and any `Tenant` name you left on purpose (with why).
- Deviations and open questions.
