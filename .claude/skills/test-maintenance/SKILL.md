---
name: test-maintenance
description: Use when asked to audit, update, or expand the .NET integration tests in Core.Test/ (Testcontainers PostgreSQL, xUnit) — checking whether existing tests still reflect the current implementation, discovering untested scenarios, or adding new coverage. Never writes a test before the user approves the proposal table. Does not cover the React client (it has no test suite). Triggers on: "add more tests", "expand test coverage", "add scenarios for every feature", "what tests are missing", "add tests to all features", "improve test coverage", "audit the tests". Run proactively after any new feature is added, together with the arch-audit skill (the quality-audit skill runs both).
---

# Test Maintenance

## Overview

Systematically bring one or more test files up to date: audit what exists, discover what is missing, **ask before writing**, then add approved tests with full XML doc comments. End by reporting any production-code changes needed to make new tests pass.

**Core principle:** Never add a test without user approval. Discovery and writing are two separate phases with a mandatory human gate between them.

---

## Mode selection

**Read the user's request first.** Two modes:

| Request | Mode |
|---|---|
| "add tests to `UserManagementTests.cs`", "expand the auth tests" — names one file or feature | **Single-file mode** — run the full 6-step workflow on that one file |
| "add more scenarios for every feature", "expand all tests", "improve coverage across the board" | **Multi-feature mode** — run Steps 1–4 (audit + proposal) for ALL test files, produce one combined proposal table, then run Step 5 after approval |

In multi-feature mode, process each file fully (Steps 1–3) before writing the combined proposal. Produce one consolidated table grouped by file. Wait for a single approval covering all files before writing any tests.

**Known test files in this project:**

```
Core.Test/
  AuthTests.cs                  — Register, Login, Logout
  RefreshTokenTests.cs          — Refresh token rotation and revocation
  UserManagementTests.cs        — CreateUser, UpdateUser, DeleteUser, ResetPassword
  UserQueryTests.cs             — GetUsers, GetUserById
  ValidationTests.cs            — FluentValidation rules across all commands
  RoleManagementTests.cs        — CreateRole, UpdateRole, AssignRolePermissions
  RoleQueryTests.cs             — GetRoles, GetAssignableRoles
  RoleLevelConstraintTests.cs   — Role level hierarchy enforcement
  PermissionQueryTests.cs       — GetPermissions, GetMyPermissions
  PermissionDelegationTests.cs  — Admins can only delegate permissions they hold
  WorkspaceScopingTests.cs      — Scoping by workspace (session workspace and shared memberships)
  ActivityLogScopingTests.cs    — GetActivityLog scoped to the caller's session workspace
  AvatarManagementTests.cs      — UploadAvatar, DeleteAvatar for another user (platform admin)
  AvatarUploadTests.cs          — UploadOwnAvatar, DeleteOwnAvatar (self-service)
  SessionWorkspaceTests.cs      — Session workspace per refresh token, caller context from membership, platform admin flag
  WorkspaceSwitchingTests.cs    — switch-workspace, my-workspaces
  CreateWorkspaceTests.cs       — POST /workspaces (self-service)
  WorkspaceManagementTests.cs   — Rename, delete, leave a workspace
  WorkspaceMemberManagementTests.cs — Members list, change member role, remove member, zero-Admin guard
  WorkspaceInviteTests.cs       — Invite, preview, accept (new and existing accounts)
  WorkspaceDeactivationCascadeTests.cs — User deactivation suspends workspaces they Admin
  (plus Account*, Address/Phone/SocialLink, Notification, Ticket, Changelog, AppSettings, SupportSession, Platform* and
   ArchitectureTests; list the folder with Glob rather than trusting this snapshot, it is only an orientation)
```

**The access model these tests must reflect** (`docs/backend/CLAUDE.md`, "Authentication & Authorization" and "Domain Model"; the original design spec is `docs/superpowers/specs/2026-10-25-workspace-migration-design.md`):
- A user is a global identity; their role lives on a `WorkspaceMembership` per workspace.
- The caller's current workspace is per session (`RefreshToken.CurrentWorkspaceId` → `workspace_id` claim → `CallerContext.WorkspaceId`), and their role/permissions come from the membership there.
- Platform administration is `User.IsPlatformAdmin`, independent of any membership. Role level 0 / the SuperAdmin role no longer exist.
- Workspaces are flat (the parent/child tenant tree was removed). Never write tests that rely on parent/child visibility.
- `User` has no `TenantId`/`RoleId` any more (the mirrors were dropped). Seed a `WorkspaceMembership` for every user a test relies on.

**Running tests (root CLAUDE.md):** `dotnet test` needs Docker (Testcontainers) and never needs or starts npm. Do not run the full suite while implementing: verify new tests with a targeted run (`dotnet test Core.Test --filter "FullyQualifiedName~<Class>"`, or the solution `BackendStarter.slnx`); the full suite runs once, right before merging to `stage`. Every new .NET test needs `/// <summary>` XML docs. The starter has no gym or other domain features, so do not write tests for any.

---

## Workflow

### Step 1 — Understand the Context

Read the target test file(s) and all relevant implementation files:

- Command/query handler(s) under test
- Validator(s) (FluentValidation rules)
- Any service the handler delegates to (`ICallerContextService`, `IWorkspaceMembershipRepository`, `ISessionWorkspaceResolver`, `IUserScopeAuthorizer`, `ITokenIssuanceService`)
- Domain entity definitions and business rules within them

Goal: know every code path — success branches, guard clauses, error codes — before auditing.

### Step 2 — Audit Existing Tests

For each existing `[Fact]` or `[Theory]`, verify:

- Does it still compile against the current command/query/response shape?
- Does the asserted error code match what the handler actually returns today?
- Does it exercise the branch it claims to exercise?
- Is the seeded data consistent with current seed GUIDs and entity constraints?

Flag any test that is stale, incorrect, or covers a code path that no longer exists.

### Step 3 — Discover Missing Coverage

Use the implementation as source of truth. For each feature, check every scenario category that applies.

#### Universal categories (check for every feature)

| Category | Scenarios to check |
|---|---|
| **Happy path — minimal** | Success with smallest valid input |
| **Happy path — maximal** | Success with all optional fields populated |
| **Anonymous caller** | No authenticated user → `Auth.Unauthorized` |
| **Not-found** | Target entity does not exist → `*.NotFound` |
| **Already-deleted** | Target is soft-deleted → `*.NotFound` |
| **Idempotency** | Same command twice — second should fail or be idempotent per spec |

#### Command features (write operations)

| Category | Scenarios to check |
|---|---|
| **Persistence** | After success, read entity back via `SeedDb()` and verify every field |
| **Partial update** | Null fields must not overwrite existing values |
| **Full replace** | Collections (e.g. addresses) must be fully replaced, not merged |
| **Other-workspace block** | Caller whose session is in workspace A cannot act on a resource of workspace B → `*.OutOfScope` |
| **Membership, not mirror** | A member of workspace W who is currently switched into another workspace is still treated as a member of W (seed the membership, point the session at the other workspace with `As(userId, email, workspaceId: otherWs)`) |
| **Self-action block** | Actions where acting on yourself is forbidden (delete self, demote self) |
| **Platform admin** | `IsPlatformAdmin` caller bypasses workspace scope even when their membership in the session workspace is a plain User |
| **Platform admin as target** | A non-platform caller cannot modify a platform admin's identity |
| **Identity vs membership** | Identity writes (`PUT/DELETE /users/{id}`, reset-password, avatar for others) are platform-admin only; workspace Admins act through the members endpoints |
| **Role-level constraint** | Admin cannot assign/set a role at or above their own level within the workspace |
| **State guard** | Cannot perform action on inactive/deactivated resource |
| **Field validation** | Each validator rule independently; boundary values; multiple violations at once |

#### Query features (read operations)

| Category | Scenarios to check |
|---|---|
| **Empty result** | No matching entities → returns empty list, not error |
| **Workspace scoping** | Non-platform caller only sees entities of their session workspace (or, for people, those sharing an active membership) |
| **Platform admin sees all** | `IsPlatformAdmin` caller gets global results regardless of session workspace |
| **Two sessions** | The same user in two sessions on different workspaces gets each workspace's results (`As(userId, workspaceId: …)`) |
| **Deleted excluded** | Soft-deleted entities not returned by default |
| **Ordering / determinism** | Results come back in a predictable order |
| **Pagination** | If query accepts page/pageSize, test first page, second page, empty page |
| **Field projection** | Returned DTO has correct fields mapped from the entity |

#### Auth features (AuthTests, RefreshTokenTests)

| Category | Scenarios to check |
|---|---|
| **Wrong credentials** | Invalid password → `Auth.InvalidCredentials` |
| **Inactive account** | Deactivated user cannot log in → `Auth.AccountDisabled` |
| **Deleted account** | Soft-deleted user cannot log in |
| **Token fields** | Access token is non-empty; refresh token cookie is set |
| **Refresh rotation** | Using a refresh token issues a new pair and revokes the old |
| **Replay attack** | Using a consumed refresh token → `Auth.TokenAlreadyUsed` |
| **Expired token** | Expired refresh token is rejected |
| **Logout revocation** | After logout, old refresh token is rejected |
| **Register duplicate** | Duplicate email → `Auth.EmailAlreadyRegistered` |
| **Register password policy** | Weak password rejected by validator |
| **Register personal workspace** | Registration creates a "Personal" workspace + Admin membership and sets `LastWorkspaceId` |
| **Login workspace choice** | Login lands in `LastWorkspaceId` when usable, else the oldest active membership; no usable workspace → `Auth.NoUsableWorkspace` / `Auth.WorkspaceDeactivated` |
| **Token claims** | `workspace_id`, `role_level` from the membership (never 0), `platform_admin` only for platform admins |
| **Refresh carries workspace** | Rotation keeps `CurrentWorkspaceId`; a removed/deactivated/deleted workspace falls back to another; no membership left → 401 without looping |
| **Revoked access** | A request after the session's membership or workspace is deactivated → `Auth.WorkspaceAccessRevoked` |

#### Role management (RoleManagementTests, RoleLevelConstraintTests)

| Category | Scenarios to check |
|---|---|
| **Level constraint — assign** | Admin cannot assign a role at or above their own level |
| **Level constraint — create** | Admin cannot create a role at or above their own level |
| **Permission delegation** | Admin cannot assign a permission they don't hold |
| **Global vs workspace role** | `Role.WorkspaceId = null` (system template, platform-admin editable only) vs a custom role of one workspace |
| **Cross-workspace role** | A custom role of workspace A is invisible and not editable from a session in workspace B |
| **No level 0** | Creating/updating a role with `Level <= 0` is rejected |
| **Duplicate name** | Same name within the same workspace → conflict error |
| **Assignable roles scoped** | `GET /workspaces/{id}/assignable-roles` only returns roles assignable in that workspace |

#### Workspace management (CreateWorkspaceTests, WorkspaceManagementTests, WorkspaceMemberManagementTests, WorkspaceInviteTests)

| Category | Scenarios to check |
|---|---|
| **Create** | Any user creates a workspace and becomes its only Admin member |
| **Zero-Admin guard** | Demoting/removing/leaving that would leave a workspace with no Admin is refused |
| **Last workspace guard** | Leaving or deleting that would leave a member with no workspace at all is refused |
| **Member visibility** | Only members (or a platform admin) can list a workspace's members |
| **Invite new vs existing** | A new email gets a `WorkspaceInvite`; an existing account gets a membership immediately |
| **Invite accept** | Accepting creates the account with email verified and no extra Personal workspace; expired/used tokens rejected |
| **Suspension** | An inactive workspace blocks switching into it and revokes sessions in it on their next request |
| **No tree** | Do not add tests for parent/child workspaces — workspaces are flat |

#### Permission features (PermissionQueryTests, PermissionDelegationTests)

| Category | Scenarios to check |
|---|---|
| **GetPermissions catalog** | Returns all permissions defined in `PermissionCatalog` |
| **GetMyPermissions** | Returns only permissions held by the caller's role |
| **Delegation — held** | Admin can grant a permission they themselves hold |
| **Delegation — not held** | Admin cannot grant a permission they don't hold → forbidden |
| **Mixed batch** | Batch assign with some held and some not → entire batch rejected |

#### Activity log (ActivityLogScopingTests)

| Category | Scenarios to check |
|---|---|
| **Workspace-scoped results** | A non-platform caller only sees entries of their session workspace |
| **Other-workspace filter** | Filtering onto a workspace other than the session's → `Activity.OutOfScope` |
| **Platform admin sees all** | Global log with no workspace filter |
| **By-user filter** | `GetActivityByUser` only returns entries for that user |
| **By-entity filter** | `GetActivityByEntity` only returns entries for that entity |
| **Empty log** | Query on a workspace with no activity → empty list |

#### Avatar features (AvatarManagementTests, AvatarUploadTests)

| Category | Scenarios to check |
|---|---|
| **Upload own** | Authenticated user can upload their own avatar |
| **Delete own** | Authenticated user can delete their own avatar (clears `AvatarUrl`) |
| **Platform admin upload for user** | A platform admin can upload another user's avatar |
| **Platform admin delete for user** | A platform admin can delete another user's avatar |
| **Workspace admin block** | A workspace Admin (not platform admin) cannot change another user's avatar → `Users.PlatformAdminOnly` |
| **File type validation** | Non-image MIME types rejected |
| **File size limit** | Files over configured max size rejected |

#### Validation rules (ValidationTests)

The `ValidationTests.cs` file covers FluentValidation rules in isolation. For every command that has a validator, check:

| Category | Scenarios to check |
|---|---|
| **Required string fields** | Empty, null, whitespace-only each rejected |
| **Length limits** | Strings at MaxLength+1 rejected; at MaxLength accepted |
| **Format rules** | Email format, phone format, URL format each individually |
| **Numeric constraints** | Negative values, zero where not allowed, boundary integers |
| **Cross-field rules** | If validator has rules combining two fields, test the boundary |
| **Valid input passes** | At least one case where all fields are valid — validator must pass |

---

### Step 4 — Confirm Before Adding (MANDATORY GATE)

**Do not write a single new test without user approval.**

Present the proposed additions as a table (group by file in multi-feature mode):

| # | File | Method name | What it tests | `[Fact]` or `[Theory]`? | InlineData (if Theory) |
|---|---|---|---|---|---|
| 1 | `UserManagementTests.cs` | `Admin_cannot_create_user_with_same_level_role` | Role-level constraint in CreateUser | Fact | — |
| 2 | `ValidationTests.cs` | `CreateUser_rejects_short_passwords` | Password MinLength rule | Theory | `"a"`, `"Ab1!"`, `"Ab1!567"` |

Also list any **stale tests** that need updating or removal, with the reason.

Wait for explicit approval. Do not proceed to Step 5 until the user says yes (or adjusts the list).

---

### Step 5 — Write the Tests

After approval, add every approved test. Rules:

1. **Every method** — existing and new — must have a `/// <summary>` XML doc comment explaining:
   - What state / seed data is set up
   - What action is taken
   - Which handler branch or business rule is exercised
   - What the expected outcome is and **why**

2. Use `IntegrationTestBase` helpers — never raw `IServiceProvider`.

3. Use `[Theory] + [InlineData]` only where Step 3 identified it; never force a `[Fact]` into a `[Theory]` just for variety.

4. For failure cases: assert both `IsSuccess == false` **and** the specific error code.

5. For success cases: assert the returned value or a post-state `SeedDb()` read — not just `IsSuccess`.

6. Keep each test class focused on one feature domain. If a scenario genuinely spans two features, put it in the file whose feature is the one being tested.

---

### Step 6 — Report Required Production Changes

After writing the tests, report per test what production code (if any) must change for it to pass:

```
Test: Admin_cannot_create_user_with_same_level_role
File: Core.Application/Features/Users/Commands/CreateUser/CreateUserCommandHandler.cs:55
Change needed: Add role-level check — if assigned role Level <= caller Level, return Result.Failure(Error.Forbidden(...))
```

If a test exercises existing correct behavior, write "No change needed — tests existing logic."

---

## Quick Reference — Project Patterns

```csharp
// Seeded role GUIDs (stable, never change)
AdminRoleId      = 00000000-0000-0000-0000-000000000001   // Level 1
UserRoleId       = 00000000-0000-0000-0000-000000000002   // Level 2
SuperAdminRoleId = Guid.Empty   // role row no longer exists. Kept only as a marker the user
                                // factories translate to AdminRoleId + IsPlatformAdmin = true.
                                // For new tests, seed IsPlatformAdmin = true explicitly instead.

// IntegrationTestBase helpers
await using var db  = SeedDb();                                   // raw DbContext for seeding
await using var ctx = As(userId, email);                          // session in the user's LastWorkspaceId,
                                                                  // else oldest active membership
await using var ctx = As(userId, email, workspaceId: wsId);       // session in a specific workspace
await using var ctx = AsAnon();                                   // unauthenticated context
ctx.Sender.Send(command)                                          // dispatch via MediatR

// Every user a test acts as or on needs a membership:
db.WorkspaceMemberships.Add(new WorkspaceMembership {
    Id = Guid.NewGuid(), UserId = userId, WorkspaceId = wsId, RoleId = AdminRoleId,
    IsActive = true, JoinedAt = DateTimeOffset.UtcNow });

// Result pattern
result.IsSuccess          // bool
result.Error.Code         // "Domain.ErrorName"
result.Error.Message      // human-readable

// Theory example
[Theory]
[InlineData("")]
[InlineData(null)]
[InlineData("   ")]
public async Task Rejects_blank_email(string? email) { ... }

// Soft-delete bypass
await db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id)

// Address collection access
await db.Addresses.CountAsync(a => a.UserId == userId)
```

---

## Common Mistakes

| Mistake | Fix |
|---|---|
| Adding tests without asking | Always present the proposal table first (Step 4) |
| Missing `/// <summary>` on existing methods | Audit ALL methods, not just new ones |
| Asserting only `IsSuccess` on happy path | Also assert return value or read DB |
| Using hardcoded `new Guid("...")` for roles | Use the named constants from `IntegrationTestBase` |
| Seeding access without a membership | Seed a `WorkspaceMembership` (user, workspace, role); nothing else grants access |
| Testing "SuperAdmin" via role level 0 | Seed `IsPlatformAdmin = true` with a normal Admin/User membership |
| Writing parent/child workspace tests | The tree is gone; test flat workspaces only |
| Running the whole suite after every change | Targeted `--filter` runs while implementing; full suite once before merging to `stage` |
| `[Theory]` with only one `[InlineData]` | Use `[Fact]` instead |
| Forgetting stale-test audit | Step 2 is mandatory before Step 3 |
| Reporting Step 6 vaguely | Pin file path and line number for each required change |
| In multi-feature mode: writing per-file after each approval | Wait for ONE combined approval, then write all files |
| Padding with unrelated scenarios | Only propose tests for code paths that actually exist in the handler |
