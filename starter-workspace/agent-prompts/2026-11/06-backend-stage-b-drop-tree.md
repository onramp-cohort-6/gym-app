# 06 — Backend: Stage B, remove the tenant tree

**Repo:** `D:\Work\Projects\starter\dotnet-backend-starter` · **Session:** NEW session
**Plan:** `starter-workspace/docs/workspace-migration.md` §1.5, §5 (and §10 for the contract table)
**Read first:** `CLAUDE.md` (all of "Authentication & Authorization", "Domain Model",
"Persistence", "Known Patterns to Preserve"); spec
`docs/superpowers/specs/2026-10-25-workspace-migration-design.md` section "Stage B" and step 4 of
"Data migration"; `.claude/skills/git-chunk-commits/SKILL.md` (commit rules).

Workspaces become flat: no parent/child tree. Stage A is merged — every permission check already
goes through `WorkspaceMembership`; the tree is now dead weight plus two endpoints that still use
it. Keep the old names (`Tenant`, `TenantId`, `/tenants`) — the rename is a later step (08).

## Setup

```bash
git fetch && git switch -c ws/stage-b origin/stage
```

## Rules

- Allowed: `Core.Domain/`, `Core.Application/`, `Core.Infrastructure/` (incl. **one** new
  migration), `Core.Api/Controllers/TenantsController.cs`, `Core.Test/`, `bruno/`, `postman/`,
  `README.md`, `CLAUDE.md`.
- Forbidden: `.claude/`, `starter-workspace/`, any renaming of Tenant → Workspace, any change to
  how scoping works (Stage A is done and reviewed), the frontend repo.
- Migration: **yes, exactly one**, named `RemoveTenantHierarchy`. No other branch adds migrations
  while this one is open.
- Commits: conventional, one per item, **no AI attribution of any kind** (no `Co-Authored-By`, no
  "Generated with", no mention of Devin/Claude/AI). Your tool may add these automatically — strip
  them before each commit and check with the grep in "Verify".
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **Pre-check: which workspaces have a parent today** (no code change, no commit).
   Run on the local dev DB (connection string in `Core.Api/appsettings.Development.json`; read-only
   query, e.g. via `docker exec` + `psql`):
   ```sql
   SELECT child."Id", child."Name", parent."Name" AS parent_name
   FROM "Tenants" child JOIN "Tenants" parent ON child."ParentTenantId" = parent."Id";
   ```
   If it returns **zero rows**, continue. If it returns rows, **stop** and report them — members of
   a former parent don't automatically keep access to its branches, and the owner decides who to
   invite before the tree goes.

2. **Remove the tree from the domain and persistence** — `Core.Domain/Identity/Tenant.cs`,
   `TenantConfiguration.cs`, `TenantRepository.cs`/`ITenantRepository.cs`, `CoreDbContext.cs`.
   - Delete `Tenant.ParentTenantId`, `Tenant.ParentTenant`, `Tenant.Children` and their EF
     configuration.
   - Delete the unique index on `(Name, ParentTenantId)`. **Do not** replace it with a unique index
     on `Name` — many workspaces are legitimately named "Personal".
   - Delete `ITenantRepository.GetHierarchyAsync` and the "children" repository method. Where a
     handler used `GetHierarchyAsync` only to check that a workspace id exists or to list all
     workspaces (`GetUsersQueryHandler`, `GetRolesQueryHandler`, `GetTenantsQueryHandler`), replace
     it with a direct query (`ExistsAsync(id)` / `GetAllAsync()` or equivalent) with the same
     behaviour.
   - Remove `ParentTenantId = null` from the `HasData` seed of "Default Organization".

3. **Delete the tree code paths** —
   - `ITenantService`, `TenantService` and its DI registration in
     `Core.Infrastructure/DependencyInjection.cs`.
   - `GetTenantChildrenQuery` (+ handler, response) and `GET /api/v1/tenants/{tenantId}/children`.
   - `CreateTenantCommand` (+ handler, validator) and `POST /api/v1/tenants`. Creating a workspace is
     `POST /api/v1/workspaces` (already exists: creator becomes its Admin member).
   - `GetTenantsQuery`'s response: drop the `ParentTenantId` field (JSON `parentTenantId`).
     Everything else in that response stays.
   - Grep must end clean: `ParentTenant`, `GetTenantChildren`, `CreateTenantCommand`,
     `ITenantService`, `GetHierarchyAsync` → no hits outside `Persistence/Migrations/`.

4. **Retire the `tenants.manage` permission** — `Core.Domain/Identity/PermissionCatalog.cs`,
   `CoreDbContext.cs` seed.
   - Remove `Names.TenantsManage`, `Policies.TenantsManage`, `Ids.TenantsManage` and its catalog
     entry. Its GUID `00000000-0000-0000-0000-000000000601` must never be reused — leave a one-line
     comment in `PermissionCatalog` saying so.
   - The Admin role seed no longer needs the `Where(p => p.Name != TenantsManage)` exclusion: Admin
     now holds the whole catalog (platform powers come from `IsPlatformAdmin`, not permissions).
   - Update the comment on `CreateWorkspaceCommand` that mentions `tenants.manage`.

5. **Migration `RemoveTenantHierarchy`** (`dotnet ef migrations add RemoveTenantHierarchy --project Core.Infrastructure --startup-project Core.Api`).
   `Up`, in this order:
   1. `UPDATE "Tenants" SET "ParentTenantId" = NULL;`
   2. `DELETE FROM "RolePermissions" WHERE "PermissionId" = '00000000-0000-0000-0000-000000000601';`
      (custom roles may hold it — must go before the permission row).
   3. Drop the FK, the indexes on `ParentTenantId` (including the `(Name, ParentTenantId)` unique
      one) and the column.
   4. Delete the `tenants.manage` permission row; insert the new Admin `RolePermissions` seed row(s)
      EF generates.
   `Down`: re-add `ParentTenantId` (nullable, all NULL), the FK and the `(Name, ParentTenantId)`
   unique index; re-insert the permission row. (Hierarchy data is not restorable — say so in a
   comment.) Read the generated file line by line: nothing else may be dropped or recreated. Apply
   it to the local dev DB (`dotnet ef database update`, both flags), and do the scratch round-trip
   below.

6. **Tests** — `Core.Test/`.
   - Delete `TenantManagementTests` cases for `CreateTenant` and `GetTenantChildren`. Keep any
     `GetTenants` case that still applies (move it into `WorkspaceManagementTests` if the file would
     be left empty) and delete the file if nothing is left.
   - `TenantScopingTests`: remove the child/grandchild seeds (lines ~108, ~287); the assertions they
     supported should now be "flat workspace" assertions, or be removed if they only proved tree
     behaviour. Say which in the report.
   - `SessionWorkspaceTests` (line ~57) uses `CreateTenantCommand` as "a platform-admin-only
     action": switch it to another platform-admin-only action that still exists (e.g.
     `GetTenantsQuery` returning a workspace the admin isn't a member of, or an `UpdateAppSettings`
     call).
   - `PermissionDelegationTests`, `PermissionQueryTests`, `RoleManagementTests` use `tenants.manage`
     as "a permission the Admin role doesn't hold". Admin now holds the whole catalog, so rebuild
     those cases with a caller whose role lacks a permission (seed a custom Level-2 role with a
     subset of permissions, membership in the workspace, and use a permission outside that subset).
     Keep each test's intent; don't delete delegation coverage.
   - `CreateWorkspaceTests` (line ~31) asserts `ParentTenantId` is null — delete that assertion.
   - `OrphanBackfillTests` inserts into `"Tenants"` with `"ParentTenantId"` in raw SQL — the test
     database runs every migration first, so after this migration that column no longer exists.
     Fix the test SQL so it still exercises the A4 backfill (it runs the backfill SQL directly, not
     through EF).
   - New tests:
     - `PermissionCatalog.All` contains no `tenants.manage` and no entry with id `…0601`.
     - `GetTenantsQuery` as platform admin returns workspaces with no `parentTenantId` property
       (assert on the response record type / serialized JSON).
     - A workspace with the same name as another can be created via `CreateWorkspaceCommand`
       (two "Personal" workspaces) — guards against a unique index on `Name` sneaking in.

7. **Docs and collections** (standing rule, Plan.md).
   - `docs-sync` skill: `CLAUDE.md` and `README.md` — domain model (no `ParentTenantId`, no tree),
     endpoint table (remove `GET /tenants/{id}/children`, `POST /tenants`; mention
     `POST /workspaces`), permission count (16), remove the remaining "tenant subtree" wording.
   - `api-collection-sync` skill: Bruno + Postman — remove the children and create-tenant requests;
     drop `tenants.manage` from `bruno/roles/assign-role-permissions.bru`'s example body; fix the
     comment in `bruno/workspaces/create-workspace.bru`.
   - `Plan.md`: Phase 19 finishing pass — mark Stage B done with a dated line.

## Verify

```bash
dotnet build
dotnet test                                    # all green; baseline on stage is 442
dotnet ef migrations list --project Core.Infrastructure --startup-project Core.Api   # linear, ends at RemoveTenantHierarchy
git grep -n -E 'ParentTenant|GetTenantChildren|CreateTenantCommand|ITenantService|GetHierarchyAsync|TenantsManage|tenants\.manage' -- ':!**/Migrations/**'   # must be empty except the "never reuse 0601" comment
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

Scratch round-trip for the migration (never on the shared dev DB): set
`ConnectionStrings__CoreDb` to a new database name, then with both project flags:
`dotnet ef database update` → `dotnet ef database update DropLegacyUserRoleAndTenantColumns` →
`dotnet ef database update`; drop the scratch database afterwards.

Run the `arch-audit` skill on the changed files; Rules 17–18 must pass.

## Report

- Item 1: the query output (row count, and the rows if any).
- Per item 2–7: done / partial / skipped — commit hash — one line.
- Migration: name, what `Up` and `Down` do, applied to dev DB (yes/no), round-trip outputs (last
  lines), scratch DB dropped (yes/no).
- Tests: baseline vs final counts; every test deleted or rewritten, with one line why.
- Contract as shipped:
  - Removed: `GET /api/v1/tenants/{tenantId}/children`, `POST /api/v1/tenants`.
  - `GET /api/v1/tenants` response: `parentTenantId` removed (list any other change — there should
    be none).
  - Permissions: `tenants.manage` removed; Admin role permission list.
- Output of the four greps in "Verify".
- Manual checks for the owner: (1) `GET /api/v1/tenants` as platform admin — no `parentTenantId`;
  (2) `POST /api/v1/workspaces` `{ "name": "Personal" }` twice — both succeed.
- Deviations and open questions.
