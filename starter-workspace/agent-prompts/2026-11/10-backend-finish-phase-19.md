# 10 — Backend: finish Phase 19 (drop the old names, docs)

**Repo:** `D:\Work\Projects\starter\dotnet-backend-starter` · **Session:** NEW session
**Plan:** `starter-workspace/docs/workspace-migration.md` §9 (and §10 for the contract)
**Read first:** `CLAUDE.md`; `.claude/skills/git-chunk-commits/SKILL.md` (commit rules);
`.claude/skills/docs-sync/SKILL.md` and `.claude/skills/api-collection-sync/SKILL.md`.

The Tenant→Workspace migration is merged in both repos (steps 01–09). Two leftovers were kept on
purpose so the frontend could move separately: the `/api/v1/tenants/*` alias routes and the
`tenant_id` token claim. The frontend no longer uses either (since step 09 it has no `tenant`
anywhere in `src`). This step removes them, renames the last test names, and brings the docs up to
date. Then Phase 19 is done.

**No migration in this step.** No behaviour change other than the two removals in items 1–2 and the
dead branch in item 3.

## Setup

Work in your **own worktree**, not the owner's main checkout (it has uncommitted files you must not
touch):

```bash
git -C D:/Work/Projects/starter/dotnet-backend-starter fetch origin
git -C D:/Work/Projects/starter/dotnet-backend-starter worktree add -b ws/finish D:/Work/Projects/starter/dotnet-backend-10 origin/stage
cd D:/Work/Projects/starter/dotnet-backend-10
```

## Rules

- Allowed: `Core.Api/`, `Core.Application/`, `Core.Infrastructure/` (no migrations), `Core.Test/`,
  `bruno/`, `postman/`, `README.md`, `CLAUDE.md`, `Plan.md`.
- Forbidden: `.claude/`, `starter-workspace/`, `docs/` (the spec and guide are history, leave
  them), any migration, the frontend repo, any change not listed below.
- **Database:** never run `dotnet ef database update` against `starter-db`. Scratch only (Verify).
- Commits: conventional, one per item, each builds and passes `dotnet test`. **No AI attribution
  of any kind** (no `Co-Authored-By`, no "Generated with", no mention of Devin/Claude/AI). Your
  tool may add these by itself — strip them before each commit and check with the grep in "Verify".
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **Remove the `/api/v1/tenants` aliases.**
   - `UpdateWorkspaceMemberRoleBody` and `InviteWorkspaceMemberBody` are declared at the bottom of
     `Core.Api/Controllers/TenantsController.cs` but used by `WorkspacesController` too. Move them
     first (into `WorkspacesController.cs`, or their own file next to it), build, then delete
     `TenantsController.cs`.
   - Fix the `WorkspacesController` doc comment that mentions `TenantsController`.
   - Tests: replace the alias tests in `WorkspaceRenameContractTests`
     (`Every_tenants_alias_route_has_an_identical_workspaces_route`,
     `TenantsController_is_hidden_from_openapi`, the `POST /api/v1/tenants` check) with one that
     asserts no controller route starts with `api/v1/tenants`.

2. **Remove the `tenant_id` claim.**
   - `Core.Infrastructure/Identity/JwtTokenProvider.cs`: send only `workspace_id`; drop the comment
     about the old name.
   - `SessionWorkspaceTests` (line ~90) and `WorkspaceSwitchingTests` (lines ~34, ~61) read
     `tenant_id`: read `workspace_id` instead.
   - New test: an issued access token has a `workspace_id` claim and **no** `tenant_id` claim.
   - Nothing else may read `tenant_id` (check `Program.cs`, middleware, `CurrentUserService`).
     Access tokens issued before this change still carry it for up to 15 minutes; that's harmless.

3. **Remove the unreachable `Users.WorkspaceRequired` branch** (decision recorded by the architect).
   `CreateUserCommandValidator` already rejects a missing `workspaceId` with 422
   `Validation.Failed` before the handler runs, so the handler's own check in
   `CreateUserCommandHandler.cs` (line ~52) can never fire through the API. Delete that branch and
   the code. Keep the validator rule as the single gate. Replace
   `CreateUser_without_workspaceId_returns_Users_WorkspaceRequired` (it calls the handler directly)
   with a test through `Mediator.Send` asserting a 422 `Validation.Failed` whose errors name
   `WorkspaceId`. If the handler dereferences `WorkspaceId` afterwards, use `.Value` with the
   validator's guarantee — don't add a new error.

4. **Rename the last test names (R6).**
   - `TenantScopingTests` → `WorkspaceScopingTests` (file and class).
   - Every remaining `tenant`/`Tenant` in `Core.Test` names, variables, comments and strings →
     `workspace`/`Workspace`, except where a test deliberately checks that an old name is gone (keep
     those strings, and list them in the report).
   - `WorkspaceRenameContractTests` keeps its name.

5. **Docs and collections.**
   - `docs-sync` skill on `README.md` and `CLAUDE.md`:
     - Remove every mention of the `/tenants` aliases and the `tenant_id` claim (README claims table,
       token diagram, endpoint section, project tree `TenantsController.cs`, test list
       `TenantScopingTests`).
     - **File storage is Cloudflare, not Cloudinary.** The code registers `LocalFileStorageService`
       or `CloudflareFileStorageService` (`Core.Infrastructure/DependencyInjection.cs`, credentials
       from the `cloudflare-storage` `AppIntegration` row). Fix the DI line, the
       `FileStorage:Provider` key description, the "File Storage" section and the project tree in
       both files; remove the README's `"Cloudinary"` appsettings example. Describe what the code
       does — read it, don't guess.
     - Fix `CLAUDE.md`'s DI list if it still names services that no longer exist.
     - `CLAUDE.md`'s endpoint table is split in two by a blank line after `POST /api/v1/roles` and
       by the alias paragraph after the workspaces rows; make it one table again.
     - "Multi-tenant SaaS" as a general description (README line 3, Phase 20's title) can stay —
       it's the industry term, not the old entity name.
   - `api-collection-sync` skill: Bruno + Postman have no `/tenants` request and no `tenant_id`
     reference left.
   - `Plan.md`:
     - Phase 19 → ✅ with a dated line (2026-11-xx) summarising Stages A, B and C and step 10.
     - The status table at the top: row 19 ✅.
     - "Recommended order": mark item 1 (housekeeping) and item 2 (Phase 19 finishing pass) done
       with what was done; Phase 9 (staging) is next.
     - `CLAUDE.md`'s roadmap table: row 19 ✅.

6. **Final sweep.** `git grep -n -i tenant -- 'Core.*' ':!**/Migrations/**'` prints only the strings
   from item 4 that check an old name is gone. Report every line.

## Verify

```bash
dotnet build
dotnet test                                    # all green; baseline on stage is 467
dotnet ef migrations list --project Core.Infrastructure --startup-project Core.Api   # unchanged: ends at RenameTenantToWorkspace, no new migration
dotnet ef migrations has-pending-model-changes --project Core.Infrastructure --startup-project Core.Api   # "No changes"
git grep -n -i tenant -- 'Core.*' ':!**/Migrations/**'                    # item 6
git grep -n -i -E '/tenants|tenant_id|cloudinary' -- README.md CLAUDE.md bruno postman   # must print nothing
git diff --name-only origin/stage...HEAD | grep -E '^(\.claude|starter-workspace|docs)/|Migrations/'   # must print nothing
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

**Manual check against a scratch DB** (never `starter-db`). Set `ConnectionStrings__CoreDb` to the
dev connection string with `Database=starter_10`, run
`dotnet ef database update --project Core.Infrastructure --startup-project Core.Api`, then
`dotnet run --project Core.Api`. Sign in as the seeded platform admin and check:

1. The access token has `workspace_id` and no `tenant_id` (decode it).
2. `GET /api/v1/tenants` → 404; `GET /api/v1/workspaces` → 200.
3. `PUT /api/v1/workspaces/{id}/members/{userId}` and `POST /api/v1/workspaces/{id}/invites` still
   work (they use the moved body records).
4. `POST /api/v1/users` without `workspaceId` → 422 `Validation.Failed` naming `WorkspaceId`.
5. `/swagger` lists no `tenants` route.

Stop the API, drop `starter_10`. Run the `arch-audit` skill on the changed files.

## Report

- Per item 1–6: done / partial / skipped — commit hash — one line.
- Tests: baseline vs final counts; tests removed, renamed or added, with one line each.
- Output of every Verify command (the tenant grep in full).
- Manual checks 1–5: what you did and saw; "scratch DB dropped: yes/no".
- Docs: what changed in README/CLAUDE.md about file storage (one line per section).
- arch-audit result.
- Deviations and open questions.
