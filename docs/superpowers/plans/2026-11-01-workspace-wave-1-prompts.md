# Workspace Migration — Wave 1 Prompts

**Date:** 2026-11-01
**Spec:** `docs/superpowers/specs/2026-10-25-workspace-migration-design.md`
**Guide:** `docs/workspace-migration-guide.html`

Wave 1 is the first set of tasks that can run at the same time. Each prompt below goes to its own
agent session. When all three finish, their branches come back for an architecture review
(checklist at the end of this file) before anything is merged into `stage`.

| Task | Repo | Branch | Scope |
|---|---|---|---|
| W1-BE-1 | backend | `fix/failing-account-tests` | The 2 pre-existing failing tests |
| W1-BE-2 | backend | `ws/stage-a-1` | Spec batches **A1 + A2** only: platform admin flag, workspace per session, caller context from membership |
| W1-FE-1 | frontend | `ws/fe-prep` | Backward-compatible prep: platform admin claim, remove branch UI, stop using `/roles/assignable` |

Stage A is split in two waves on purpose. A1 + A2 change how every request is authorized, so they
get reviewed on their own before A3–A5 (scoping rewrites per feature) build on top of them.

**Rules for every agent (repeated in each prompt):** work only on your branch; push it to `origin`;
do **not** open a PR, merge, or push to `stage`; do not rewrite history after pushing; stay inside
your scope; finish with the handoff report in the exact format below.

---

## W1-BE-1 — Fix the two failing tests

```text
You are working in D:\Work\Projects\starter\dotnet-backend-starter (.NET 10, Clean Architecture, CQRS with MediatR, PostgreSQL, xUnit + Testcontainers). Read CLAUDE.md first and follow its rules.

TASK
Two integration tests in Core.Test have been failing since before the recent workspace work, and are unrelated to it: AccountBillingTests and AccountNotificationsTests. Find out why and fix the real cause. Docker must be running for the tests.

STEPS
1. git fetch origin, then create branch `fix/failing-account-tests` from `origin/stage`.
2. Run each class on its own and read the failures:
   dotnet test Core.Test --filter "FullyQualifiedName~AccountBillingTests"
   dotnet test Core.Test --filter "FullyQualifiedName~AccountNotificationsTests"
3. Find the root cause before changing anything. Decide whether the test or the production code is wrong, and collect evidence (the failing assertion, the code path, git log/blame for when it broke).
4. Fix the cause. Do not weaken or delete an assertion just to make it pass. If the test is wrong, explain exactly why.
5. Run the full suite with `dotnet test` and confirm it is green.
6. Commit with a conventional message, e.g. `fix(account): ...`. One commit per independent fix.

SCOPE
- Allowed: the code behind these two test classes and the tests themselves.
- Not allowed: anything tenant- or workspace-related (Tenant, WorkspaceMembership, CallerContextService, auth/token code). Another agent is changing that area right now.

RULES
- Push your branch to origin. Do NOT open a PR, merge, or push to `stage`. Do not rewrite history after pushing.
- If the root cause turns out to be in workspace/tenant code, stop and report instead of fixing it.

FINISH WITH THIS HANDOFF REPORT (exact headings):
## Handoff: W1-BE-1
- Branch / base commit / head commit:
- Commits (hash + subject):
- Root cause, per test class (with evidence):
- What changed and why (files):
- Test results: full suite before (passed/failed/skipped) and after:
- Deviations from this prompt:
- Open questions / risks:
```

---

## W1-BE-2 — Stage A, batches A1 + A2

```text
You are working in D:\Work\Projects\starter\dotnet-backend-starter (.NET 10, Clean Architecture, CQRS with MediatR, PostgreSQL, xUnit + Testcontainers). You are implementing part of an agreed architecture; an architect will review your branch afterwards.

READ FIRST, in full
1. CLAUDE.md (rules you must follow: Result pattern, never read claims in handlers, register services only in DependencyInjection.cs, EF migrations with both flags, stable seed GUIDs).
2. Plan.md, the "Phase 19" section, especially "Finishing pass".
3. docs/superpowers/specs/2026-10-25-workspace-migration-design.md: the whole spec. It is the source of truth.

TASK
Implement batches A1 and A2 from the spec's Stage A table, and nothing beyond them. A3 to A5 (rewriting per-feature scoping, notifications, POST /users, dropping Users.TenantId/RoleId) are a later task. Keep the existing names (Tenant, TenantId) everywhere; renaming happens much later.

A1: platform admin flag and new columns
- Add `User.IsPlatformAdmin` (bool), `User.LastWorkspaceId` (Guid?, FK to Tenants, ON DELETE SET NULL), `RefreshToken.CurrentWorkspaceId` (Guid?, FK to Tenants, ON DELETE SET NULL). It is nullable on purpose: deleting a workspace must not delete or break the sessions pointing at it; a null value is handled by the login fallback rule on the next refresh (architect decision, overrides the spec's "then make it non-null").
- One migration with the backfills from the spec's "Data migration" steps 1 to 3:
  * users whose RoleId is the seeded SuperAdmin role get IsPlatformAdmin = true; any WorkspaceMembership whose RoleId is SuperAdmin becomes Admin; then the SuperAdmin role and its RolePermissions are removed (update the HasData seed in CoreDbContext to match, and DatabaseSeeder, which currently seeds the super user with the SuperAdmin role: it must create IsPlatformAdmin = true plus an Admin membership in "Default Organization").
  * Users.LastWorkspaceId = Users.TenantId.
  * RefreshTokens.CurrentWorkspaceId filled from the owning user's TenantId. Rows left null are fine (fallback rule applies on refresh).
- Read the generated migration line by line. Nothing may be dropped and recreated by accident. Apply it to the local dev database (connection string in Core.Api/appsettings.Development.json).
- `CallerContext` gains `bool IsPlatformAdmin`. Replace every `RoleLevel == 0` / `RoleLevel != 0` platform check (41 occurrences across Core.Application, Core.Infrastructure, Core.Api) with `IsPlatformAdmin`. Read each one: a few compare levels for role hierarchy rather than meaning "is SuperAdmin"; leave those as level comparisons and list them in your report.
- The `role_level` claim must never be 0 after this batch.

A2: workspace per session, caller context from membership
- Login (LoginQueryHandler and the MFA path in VerifyMfaCommandHandler): pick the session's workspace = User.LastWorkspaceId if that membership is active and the workspace is active, otherwise the oldest active membership. Store it on the new refresh token's CurrentWorkspaceId.
- Refresh (RefreshCommandHandler): copy CurrentWorkspaceId forward like SessionId. If it is null, or that membership or workspace is no longer active, fall back with the login rule. If the user has no active membership at all, refresh fails with 401 (don't loop).
- Switch (SwitchWorkspaceCommandHandler): set CurrentWorkspaceId on the rotated token and User.LastWorkspaceId. It must NOT write User.TenantId or User.RoleId any more.
- ITokenIssuanceService.IssueAsync takes the workspace id explicitly and mints claims from the membership: `workspace_id` and `tenant_id` (same value), `role_level` and `permission` from the membership's role, `platform_admin` = "true" only for platform admins (omit otherwise). Platform admins also get every permission in PermissionCatalog. Update its XML doc comment, which currently describes the old mechanism.
- ICurrentUserService gains `WorkspaceId` read from the `workspace_id` claim.
- CallerContextService (Decision 3 in the spec): load the user (unchanged), then the WorkspaceMembership for (user, WorkspaceId claim) with Role and Workspace. If the claim is missing, the membership is missing or inactive, or the workspace is inactive, return 401 with error code `Auth.WorkspaceAccessRevoked`. Role id, role level and permissions come from the membership's role. `CallerContext.TenantId` is now that workspace id (keep the property name for now).
- User.TenantId and User.RoleId still exist in this wave. Keep writing them in Switch so code that A3 hasn't migrated yet still works, but nothing in auth may READ them any more. Add a `// TODO(A5): remove` comment where they are written.

TESTS
- Core.Test's `As(userId, email, sessionId)` helper is used ~415 times. Add an optional workspaceId; when it's not given, resolve it from the user's LastWorkspaceId or oldest active membership in the test database, so existing tests keep working without edits. TestCurrentUserService gains WorkspaceId.
- New tests, at minimum:
  * a platform admin creates a workspace, switches into it, and still passes a platform-admin-only action (spec bug 1);
  * two sessions of the same user in different workspaces at the same time each see their own workspace (spec bug 4);
  * a member removed from a workspace gets Auth.WorkspaceAccessRevoked on the next request;
  * changing a member's role takes effect on the next request without a new token;
  * refresh after the current workspace was deactivated lands in another workspace;
  * migration backfill: the seeded super user ends up IsPlatformAdmin with an Admin membership.
- Existing WorkspaceSwitchingTests must still pass; update them only where they asserted the old User.TenantId/RoleId behaviour, and say which.
- Baseline first: run `dotnet test` on the fresh branch and record results. AccountBillingTests and AccountNotificationsTests may fail; another agent is fixing them. Any OTHER failure at the end is yours.

STEPS
1. git fetch origin, then create branch `ws/stage-a-1` from `origin/stage`.
2. Baseline test run.
3. A1, with tests. `dotnet build` + `dotnet test`. Commit: `feat(workspace): A1 platform admin flag and session workspace columns`.
4. A2, with tests. `dotnet build` + `dotnet test`. Commit: `feat(workspace): A2 resolve caller context through membership`.
5. Update the Bruno collection for anything whose request/response changed (use the api-collection-sync skill). Separate commit.
6. Run the arch-audit skill and fix what it reports in code you touched.
7. Start the API (dotnet run --project Core.Api) and verify by hand with two accounts: log in, switch workspace, reload; log in as the same user in a second browser and switch to a different workspace, confirm each keeps its own; remove a member while they're logged in and confirm their next call is 401 Auth.WorkspaceAccessRevoked followed by a successful refresh into another workspace.

SCOPE
- In scope: Core.Domain/Identity (User, RefreshToken), migrations, CoreDbContext seed, DatabaseSeeder, auth handlers (Login, VerifyMfa, Refresh, SwitchWorkspace, Register only if needed), TokenIssuanceService, JwtTokenProvider, CurrentUserService, CallerContextService/CallerContext, the RoleLevel==0 checks, Core.Test infrastructure + new tests, Bruno.
- Out of scope: rewriting tenant-tree scoping in roles/activity/notifications/tickets/users handlers (A3), notification recipients and POST /users (A4), dropping columns (A5), any renaming, any frontend change.

RULES
- Push your branch to origin. Do NOT open a PR, merge, or push to `stage`. Do not rewrite history after pushing.
- Do not quietly deviate from the spec. If the spec is wrong or incomplete, make the smallest reasonable choice, mark it in code with a comment, and list it under Deviations. If a choice would change behaviour users can see beyond what the spec describes, stop and ask.
- Never weaken an existing test to make it pass.

FINISH WITH THIS HANDOFF REPORT (exact headings):
## Handoff: W1-BE-2
- Branch / base commit / head commit:
- Commits (hash + subject):
- A1, what changed (files):
- A2, what changed (files):
- RoleLevel checks: how many became IsPlatformAdmin, which stayed as level comparisons and why:
- Migration(s): name, what each backfill does, applied locally (yes/no), drops/recreates checked (yes/no):
- New tests (class.method) and what each proves:
- Existing tests changed and why:
- Test results: baseline vs final (passed/failed/skipped):
- Manual verification: what you did and what you saw:
- API contract as implemented (claims, error codes, any response shape changes):
- Deviations from the spec:
- Open questions / risks for A3–A5:
```

---

## W1-FE-1 — Frontend prep (works with today's backend)

```text
You are working in D:\Work\Projects\starter\react-admin-starter (React + TypeScript + Vite + Tailwind). Read CLAUDE.md first and follow its rules. An architect will review your branch afterwards.

CONTEXT
The backend is moving to Notion-style flat workspaces. The design is in D:\Work\Projects\starter\dotnet-backend-starter\docs\superpowers\specs\2026-10-25-workspace-migration-design.md (read Decision 1 and the Stage B section). Your task is preparation that must keep working against the backend as it is on `stage` today AND keep working after the backend's next changes.

TASK
1. git fetch origin, then create branch `ws/fe-prep` from `origin/stage`.
2. Platform admin flag. In src/auth/AuthProvider.tsx the `super_admin` authority is currently granted when the `role_level` claim is 0. Grant it when the `platform_admin` claim is "true" OR role_level is 0. The backend will soon stop issuing level 0 and start sending `platform_admin`, so both must work. Search the rest of src for anything else that treats roleLevel 0 (or `<= 0`) as "super admin" and route it through the same authority check; list each place in your report. Note src/features/workspace-switcher uses `roleLevel <= 1` to mean "admin of this workspace": that one stays.
3. Remove the tenant tree from the UI (the backend removes it soon):
   - src/features/workspaces: remove the Parent Workspace column, filter and form select, "Add Branch Workspace", the branches drawer, and any code reading `parentTenantId`.
   - src/configs/endpoint.config.ts: remove `tenantChildren` and every caller.
   - src/domain/interfaces/ITenant.ts and src/domain/mock/tenantsData.ts: remove `parentTenantId`.
   - Creating a workspace from the Super Admin console must create a standalone workspace. Check what the current create call sends; if it relies on `POST /tenants` with a parent, keep `POST /tenants` with no parent for now and note it in the report (the backend replaces it with `POST /workspaces` later).
4. Stop using `GET /roles/assignable` (endpoint.config `assignableRoles`). Wherever a role is picked for a user (Users create and edit forms), call `GET /tenants/{id}/assignable-roles` for the workspace selected in the form; AddMemberDialog and ManageWorkspaceDrawer already do this, reuse their API function. Read the backend handler (Core.Application/Features/Workspaces/Queries/GetWorkspaceAssignableRoles) to confirm what it returns for a Super Admin and for a workspace Admin, and handle "no workspace selected yet" in the form (disable the role select until one is picked). Then remove `assignableRoles` from endpoint.config.ts.
5. `npm run build`, `npm run lint` and `npm run prettier` must be clean.
6. Run the app against the local backend (backend: `dotnet run --project Core.Api` in the backend repo, on branch `stage`) and click through: Super Admin Workspaces console (list, create, add member), Users create and edit (role picker), workspace switcher. Fix anything you broke.
7. Commit in small logical commits (`feat(auth): ...`, `refactor(workspaces): ...`, `refactor(users): ...`).

SCOPE
- In scope: AuthProvider, workspaces feature, users create/edit forms and hooks, endpoint.config.ts, ITenant + mock data, API functions those use.
- Out of scope: renaming Tenant to Workspace in code (a later task does it; don't rename ITenant, tenantApi.ts or props), any backend change, notifications/activity/roles features except where step 2 finds a roleLevel-0 check.

RULES
- Push your branch to origin. Do NOT open a PR, merge, or push to `stage`. Do not rewrite history after pushing.
- If something can't be done without a backend change, don't work around it with hacks: leave it, and list it in the report.

FINISH WITH THIS HANDOFF REPORT (exact headings):
## Handoff: W1-FE-1
- Branch / base commit / head commit:
- Commits (hash + subject):
- Platform admin: files changed, every roleLevel-0 place found and what you did with it:
- Tree removal: files changed, components deleted:
- Role picker: which forms changed, how "no workspace selected" is handled, what the backend handler returns for Super Admin vs workspace Admin:
- build / lint / prettier output (pass/fail):
- Manual check: screens clicked and result:
- Things that need a backend change:
- Deviations from this prompt:
```

---

## Architect review checklist (used when the branches come back)

For every branch:
- Diff stays inside the stated scope; no unrelated reformatting.
- CLAUDE.md rules: Result pattern, no claims read in handlers, DI only in `DependencyInjection.cs`,
  migrations with both flags, stable seed GUIDs, UTC only.
- Build, full test suite and (frontend) lint/prettier re-run by the reviewer, not taken from the report.
- Report matches the commits.

W1-BE-2 specifically:
- Migration: no accidental drop/recreate; backfill order correct (membership role fix before the
  SuperAdmin role delete); `CurrentWorkspaceId` and `LastWorkspaceId` nullable with
  ON DELETE SET NULL, so deleting a workspace leaves sessions intact; seed `HasData` and
  `DatabaseSeeder` agree with the migration; applies cleanly to a fresh DB and to an existing dev DB.
- No auth path reads `User.TenantId`/`User.RoleId` (grep `TokenIssuanceService`, `CallerContextService`,
  `JwtTokenProvider`, Login/Refresh/VerifyMfa/Switch).
- Every former `RoleLevel == 0` site reviewed; the ones kept as level comparisons are genuinely
  hierarchy checks.
- `CallerContextService` still loads once per request (cached), one membership query, no N+1.
- `Auth.WorkspaceAccessRevoked` returned as 401, and the refresh fallback can't loop.
- `As()` helper change didn't hide real failures (spot-check tests that previously relied on
  `User.TenantId`).
- Claims exactly as the shared contract: `workspace_id`, `tenant_id`, `platform_admin`, `role_level` ≠ 0.

W1-FE-1 specifically:
- `super_admin` granted by `platform_admin` claim and by level 0; nothing else depends on level 0.
- No remaining reference to `parentTenantId`, `tenantChildren`, `assignableRoles`.
- Role picker disabled until a workspace is selected; works for Super Admin and workspace Admin.
- Still works against current `stage` backend.

Cross-branch:
- W1-FE-1's claim handling matches what W1-BE-2 actually mints.
- W1-BE-1 didn't touch workspace/auth code.
- Merge order into `stage`: W1-BE-1 → W1-BE-2 → W1-FE-1, then wave 2 (A3–A5 + FE-2).
