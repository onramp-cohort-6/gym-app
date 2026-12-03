---
name: arch-audit
description: Read-only audit of the .NET backend (Core.Domain/Application/Infrastructure/Api at the repo root, not Core.Client/) for violations of its 20 established rules — 10 Clean Architecture rules (layering, CQRS, Result pattern, RBAC), 6 performance/cleanliness rules (N+1 queries, missing AsNoTracking, sync blocking, unbounded queries, unused NuGet packages, dead private methods), 2 workspace-model rules (scoping through the session workspace membership, platform admin via IsPlatformAdmin never role level 0) and 2 repository-model rules (UTC-only timestamps, the client staying out of the backend layers). The React client has its own arch-audit skill under Core.Client/.claude/skills. Invoke whenever a developer asks to check the code for rule violations, run an architecture audit, verify CQRS or Result pattern compliance, check if new code follows the patterns, review whether a feature was added correctly, or check for performance issues or unused code. Also triggers on phrases like "does this violate our rules", "check if we're following the patterns", "audit the code", "are we doing this right", "check the new feature for issues", "did I break any rules", "check for performance issues", "find unused packages", or "clean up dead code". Use this proactively after any new feature is added to catch violations early.
---

# Architecture Rule Auditor

Scans the backend for violations of 20 rules — 10 Clean Architecture rules, 6 performance/cleanliness rules, 2 workspace-model rules and 2 repository-model rules — defined in the root `CLAUDE.md`, `docs/backend/CLAUDE.md` (the authoritative backend guide), `docs/backend/README.md` and the workspace migration spec (`docs/superpowers/specs/2026-10-25-workspace-migration-design.md`). This skill only reads and reports; it never edits files. It audits the backend only: use the `arch-audit` skill in `Core.Client/.claude/skills` for the React client. The project is a .NET Clean Architecture backend with CQRS, a Result pattern, repository interfaces, and strict layering conventions.

## Layers and what lives where

```
Core.Domain          → Entities only. Zero framework deps.
Core.Application     → CQRS handlers, validators, behaviors, interfaces. No EF/DbContext, no HTTP.
Core.Infrastructure  → EF Core, repos, JWT, hashing. Implements Application interfaces.
Core.Api             → Controllers, middleware, DI root (Program.cs).
```

## Targeted vs full audit

**Read the user's request first.** Two modes:

- **Full audit** (default): user asks to "audit the codebase", "check everything", or "make sure we follow all patterns" — run all 20 rules (10 architecture + 6 performance/cleanliness + 2 workspace-model + 2 repository-model).
- **Targeted check**: user asks about specific rules, symptoms, or topics — e.g. "do we ever throw in handlers?", "check Rule 1 and Rule 3", "are we reading claims anywhere?" — run **only the relevant rules** and produce a focused report for just those. Do not pad with unrelated checks.

When in targeted mode, explicitly say at the top: *"Checking Rule N and Rule M only (as requested). Run a full audit for complete coverage."*

---

## The 10 rules to audit

Work through each applicable rule. For every rule: run the Grep, read flagged files for context, then record findings. If nothing is found, mark it clean.

---

### Rule 1 — Never throw across layer boundaries

Handlers must return `Result.Failure(...)`, never throw. There are two forms of this violation:

**Form A — throws in feature handlers**  
**Grep**: `throw` in `Core.Application/Features/` — any `.cs` file.  
**Exclude**: `Core.Application/Common/Behaviors/UnhandledExceptionBehavior.cs` and `ValidationBehavior.cs` — defensive guard throws there are intentional infrastructure guards, not business logic.  
**Violation**: Any `throw` statement in a Command or Query handler outside those two files.

**Form B — infrastructure services that throw instead of returning Result**  
The interface contract between Application and Infrastructure must also respect this rule. If an Application-layer interface (e.g. `ICallerContextService`) declares a method that throws an exception on failure, every handler that calls it is forced to wrap in `try/catch (SomeException)` just to convert it back to `Result.Failure` — that is exception-based cross-layer signalling.  
**Check**: Search for `try` blocks in `Core.Application/Features/` handlers that catch a specific exception type and return `Result.Failure`. If you find them, the underlying interface should return `Result<T>` instead.  
**Violation**: Any handler that `catch`es a specific exception just to convert it to `Result.Failure` (e.g. `catch (UnauthorizedAccessException)` in `UpdateUserCommandHandler`).

---

### Rule 2 — Never read JWT claims directly in handlers

Handlers must use `ICallerContextService`, which validates the caller is still active, resolves the `WorkspaceMembership` for the session's workspace (the `workspace_id` claim), and caches the result per request. Two interfaces exist — only one is correct for handlers:

| Interface | What it does | Allowed in handlers? |
|---|---|---|
| `ICallerContextService` | Validates user active in DB, resolves the session workspace membership, returns full `CallerContext` (IsPlatformAdmin, WorkspaceId = session workspace, role and permissions from the membership). Per-request cached. | ✅ Yes |
| `ICurrentUserService` | Thin wrapper that reads `UserId` and `Email` directly from the JWT via `IHttpContextAccessor`. No DB validation. | ❌ No |

Using `ICurrentUserService` in a handler is a violation — it bypasses active-user validation, skips the per-request cache, and forces a redundant `GetByIdWithRoleAsync` call to load the same user data that `ICallerContextService` already provides.

**Grep 1**: `IHttpContextAccessor` in `Core.Application/` — any `.cs` file.  
**Grep 2**: `ICurrentUserService` in `Core.Application/Features/` — any handler or validator file.  
**Grep 3**: `\.User\.Claims|\.HttpContext\.` in `Core.Application/Features/`.  
**Violation**: Any of these found in a handler or validator in the Application layer.
**Known exception**: `ICurrentUserService` in the auth handlers (Login, VerifyMfa, Refresh, SwitchWorkspace, Logout) for `IpAddress`/`UserAgent`/refresh-cookie context — those run before a caller context exists. Rule 2 is about reading identity, not request metadata.

---

### Rule 3 — Never manually set audit fields

`CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` are auto-populated by `AuditableEntityInterceptor` on every `SaveChanges`. Nobody else touches them — not in handlers, not in object initializers, not in constructors.

**Grep**: `\bCreatedAt\s*=|\bCreatedBy\s*=|\bUpdatedAt\s*=|\bUpdatedBy\s*=` across all `.cs` files.

> The `\b` word-boundary prefix catches both forms:
> - Property assignment: `entity.CreatedAt = DateTimeOffset.UtcNow`
> - Object initializer: `new RefreshToken { CreatedAt = DateTimeOffset.UtcNow, ... }`

**Files to exclude from violations**: `AuditableEntityInterceptor.cs` (owns these fields) and `AuditableEntity.cs` (property declarations).  
**Violation**: Any assignment to these fields anywhere else — handlers, object initializers, repos, controllers.

---

### Rule 4 — Never register services directly in Program.cs
All service registrations belong in `AddApplication()` (Core.Application/DependencyInjection.cs) or `AddInfrastructure()` (Core.Infrastructure/DependencyInjection.cs).

**Read**: `Core.Api/Program.cs` — look for `.AddScoped`, `.AddTransient`, `.AddSingleton` calls that are NOT delegated to `AddApplication` or `AddInfrastructure`.  
**Allowed in Program.cs**: Framework registrations (`AddControllers`, `AddAuthentication`, `AddAuthorization`, `AddRateLimiter`, `AddHealthChecks`, `AddOpenApi`, `AddSerilog`, etc.) and the two DI extension calls.  
**Violation**: Any domain/application/infrastructure service registered directly in Program.cs.

---

### Rule 5 — Never hardcode permission strings in Authorize attributes
Controllers must use `PermissionCatalog.Policies.*` constants, never inline strings.

**Grep**: `Policy\s*=\s*"` in `Core.Api/Controllers/` — finds `[Authorize(Policy = "some.string")]`.  
**Violation**: Any policy string that's a literal string instead of a `PermissionCatalog.Policies.*` reference.

---

### Rule 6 — Handlers must not inject CoreDbContext directly
Application layer handlers depend on repository interfaces, never on `CoreDbContext` or EF `DbSet<T>` directly.

**Grep**: `CoreDbContext` in `Core.Application/` — any `.cs` file.  
Also grep: `DbSet<` in `Core.Application/Features/`.  
**Violation**: Any handler or service in the Application layer that takes `CoreDbContext` as a constructor parameter or references a `DbSet`.

---

### Rule 7 — Seed data must use stable GUIDs
`HasData(...)` calls in `OnModelCreating` or entity configuration files must use hardcoded GUID literals, not `Guid.NewGuid()`. Random GUIDs break idempotent re-runs and create duplicate seed rows on each migration.

**Grep**: `Guid\.NewGuid\(\)` in `Core.Infrastructure/Persistence/` — any `.cs` file.  
**Context check**: Read the file around the match. If the `Guid.NewGuid()` is inside a `HasData(...)` or inside `OnModelCreating`, it's a violation. If it's in a normal service method (e.g., generating a refresh token ID), it's fine.  
**Violation**: `Guid.NewGuid()` used inside seed data / `HasData` calls.

---

### Rule 8 — EF migration commands must always include both project flags
Any documented `dotnet ef` command must include `--project Core.Infrastructure` AND `--startup-project Core.Api`. Missing either flag causes the wrong project to be targeted.

**Grep**: `dotnet ef migrations add|dotnet ef database update|dotnet ef migrations remove` in `*.md`, `*.sh`, `*.ps1`, `*.yml` files.  
**Check**: Each match must have both `--project` and `--startup-project` present on the same line or in context.  
**Violation**: Any `dotnet ef` command that omits either flag.

---

### Rule 9 — Controllers must use `this.ToActionResult()` for result mapping
When a controller action sends a command/query via `_mediator.Send(...)` and gets back a `Result<T>`, it must return `this.ToActionResult(result)`. Manual status-code returns (`return Ok(...)`, `return NotFound()`, etc.) bypass the standardized error mapping.

**Grep**: `_mediator\.Send` in `Core.Api/Controllers/` — find all actions that call mediator.  
**For each match**: Read that controller method. Check that the result flows into `this.ToActionResult(...)`.  
**Violation**: Any controller action that uses `return Ok(...)`, `return NotFound()`, etc. on a `Result<T>` instead of `this.ToActionResult(result)`.

---

### Rule 10 — All permissions must be defined in PermissionCatalog.cs
New permissions must be added to `Core.Domain/Identity/PermissionCatalog.cs`. Permission strings must never be invented elsewhere.

**Grep**: `"[a-z]+\.[a-z]+"` (dotted lowercase strings) across all `.cs` files **excluding** `PermissionCatalog.cs`.  
**Filter**: Only flag strings that look like permissions (match the `word.word` pattern and are used in authorization or policy contexts).  
**Also check**: `[Authorize(Policy = PermissionCatalog.Policies.SomeNewPerm)]` — verify that `SomeNewPerm` actually exists in `PermissionCatalog.cs`. If a controller references a policy constant that isn't defined in the catalog, that's a violation too.

---

## Performance & Code Cleanliness Rules

These run in addition to the 10 architecture rules. Include them in a full audit, or run individually when the user asks about performance, N+1, unused code, or cleanup.

---

### Rule 11 — No N+1 queries (DB call inside a loop)

An N+1 query is a loop that makes a separate DB round-trip for each iteration. For a list of 100 items this means 101 queries where 1 batch query would do. It is the single most common EF Core performance killer.

**Pattern to look for**: an `await *Async(` call that appears inside a `foreach` or `for` loop body in any handler or repository.

**Grep 1**: `foreach` in `Core.Application/Features/` and `Core.Infrastructure/Persistence/Repositories/`  
**For each match**: Read that method. Check if the loop body contains any `await` call to a repository or DbContext method.  
**Safe**: looping over in-memory collections (DTOs, value objects from `request.*`) — those do not hit the DB.  
**Violation**: looping over entity IDs or objects while calling `repo.GetAsync(id)`, `dbContext.X.FindAsync(id)`, or any other DB operation per iteration.  
**Fix**: Replace with a batch repository method: `GetByIdsAsync(IReadOnlyCollection<Guid> ids)` that runs one `WHERE id IN (...)` query.

---

### Rule 12 — Read-only EF queries must use AsNoTracking()

By default, EF Core tracks every entity it loads — storing a snapshot in memory to detect changes on `SaveChanges`. Query handlers and read repositories never call `SaveChanges`, so tracking is pure overhead: wasted memory, slower queries, risk of stale tracked entities leaking state.

**Grep**: `.ToListAsync\(|\.FirstOrDefaultAsync\(|\.SingleOrDefaultAsync\(|\.ToArrayAsync\(` in `Core.Infrastructure/Persistence/Repositories/`  
**For each match**: Read the surrounding LINQ chain. If the query is in a `*QueryRepository` file or a read-only method that never calls `SaveChanges`, check whether `.AsNoTracking()` appears in that chain.  
**Violation**: Any read-only EF query (in a QueryRepository or a repository method whose purpose is clearly read-only) that does not chain `.AsNoTracking()` before the terminal operator.  
**Fix**: Add `.AsNoTracking()` immediately after `dbContext.EntityName` and before `.Where(...)`.

```csharp
// Violation
var users = await dbContext.Users.Include(u => u.Role).ToListAsync(ct);

// Fix
var users = await dbContext.Users.AsNoTracking().Include(u => u.Role).ToListAsync(ct);
```

---

### Rule 13 — No synchronous blocking on async code

Calling `.Result`, `.Wait()`, or `.GetAwaiter().GetResult()` on a `Task` blocks the calling thread synchronously. Under ASP.NET Core's thread pool this causes deadlocks and degrades throughput under load. There is never a legitimate reason for these in controller or handler code.

**Grep**: `\.Result\b|\.Wait\(\)|\.GetAwaiter\(\)\.GetResult\(\)` across all `.cs` files excluding test files.  
**False positive to exclude**: `.Result` on `Result<T>` (the project's own result type — `result.IsSuccess`, `result.Value`) — this is a property access on a value type, not async blocking. Distinguish by context: is `.Result` on a `Task<...>` variable, or on a `Result<...>` variable?  
**Violation**: `.Result` on a `Task`, or `.Wait()` / `.GetAwaiter().GetResult()` anywhere in non-test code.  
**Fix**: Replace with `await` and propagate async through the call chain.

---

### Rule 14 — Unbounded list queries must have pagination

Any repository method that returns `List<T>` of entities without a `.Take()` / `.Skip()` constraint can load arbitrarily large result sets into memory. One large workspace or a busy activity log will degrade the whole API.

**Grep**: `public.*Task<List<` in `Core.Infrastructure/Persistence/Repositories/` — find all methods that return a list.  
**For each match**: Read the method body. Check whether `.Take(` appears anywhere in the LINQ chain.  
**Exempt**: Methods that already accept `pageSize` and `page` parameters and use `.Skip().Take()`.  
**Violation**: Any public repository method returning `List<T>` that loads from the DB with no upper bound — no `.Take(n)` and no pagination parameters.  
**Fix**: Add `int page, int pageSize` parameters and chain `.Skip((page-1)*pageSize).Take(pageSize)`, or add a hard cap (`.Take(maxResults)`) if the caller controls the window another way.

---

### Rule 15 — No unused NuGet packages

Packages that are listed in `.csproj` but not used in code add to compile time, restore time, dependency surface, and CVE exposure. Check each project.

**How to check**:

1. **Read each `.csproj`** and list every `<PackageReference>`.
2. **For each package**, grep for its primary namespace or types in the project's `.cs` files:

| Package | What to grep for |
|---|---|
| `AutoMapper` | `IMapper`, `\.Map\(`, `CreateMap`, `Profile` base class |
| `FluentValidation` | `AbstractValidator`, `IRuleBuilder`, `RuleFor\(` |
| `MediatR` | `IRequest`, `IRequestHandler`, `ISender` |
| `Serilog.*` | `Log\.`, `ILogger`, `UseSerilog` |
| `SixLabors.ImageSharp` | `Image\.`, `SixLabors\.` |
| `Cloudinary*` | `Cloudinary`, `CloudinaryDotNet` |
| Any other package | grep for the root namespace (e.g. `using AutoMapper`) |

3. If a package has zero matches in the project that references it, **it is unused**.

**Known finding in earlier versions of this codebase (verify, do not assume)**: `AutoMapper` and `AutoMapper.Extensions.Microsoft.DependencyInjection` in `Core.Application.csproj` — `IMapper` is never injected anywhere; `services.AddAutoMapper(assembly)` is registered but produces no mappings. Both packages should be removed.

---

### Rule 16 — No dead private methods

Private methods that are defined but never called anywhere are dead code: they confuse readers, bloat files, and are never tested.

**How to check**:

1. **Grep**: `private\s+\w.*\s+(\w+)\s*\(` in all `.cs` files (excluding test files and generated files like `*.Designer.cs`). This finds private method declarations.
2. **For each method name found**: grep the entire project for calls to that method name. A call looks like `MethodName(` — grep for the exact name with `(` following.
3. If the only occurrence is the declaration itself, the method is dead.

**False positives to exclude**:
- `Dispose(bool)` — called by the dispose pattern even if only one overload is visible
- Constructors
- Methods with `[Obsolete]` attribute (intentionally kept for API compat)
- Methods in classes that implement an interface (the interface may call them via reflection or DI)

**Violation**: A private method that has exactly one occurrence in a project-wide grep (the declaration itself) with no callers.  
**Fix**: Delete the method. If it was meant to be used, wire it up.

---

## Workspace-Model Rules

These encode the identity/membership split (Plan.md Phase 19, design spec Decisions 1–4). A
person is a global identity; what they may do comes from their `WorkspaceMembership` in the
session's current workspace; platform administration is a flag on the identity.

---

### Rule 17 — Scope through the session workspace membership (regression check: the tenant tree and the user mirrors are gone)

- The caller's workspace is `caller.WorkspaceId` (the session workspace, resolved by `CallerContextService` from the membership). Their role/level/permissions are the membership's.
- Another user's relationship to a workspace is a `WorkspaceMembership` row (`IWorkspaceMembershipRepository`), never a `TenantId`/`RoleId` column on `User` (those no longer exist).
- Visibility between people is "shares an active membership" (`GetConnectedUserIdsAsync`), not a parent/child tenant subtree.

**Grep 1**: `ITenantService|GetDescendantTenantIdsAsync|IsSameOrDescendantTenantAsync` in `Core.Application/` and `Core.Infrastructure/`.
**Allowed**: nowhere. The tenant tree was removed; any hit is a regression (or a stale name left in a comment, which should be reworded).
**Grep 2**: `\bTenantId\b|\.User\.RoleId|user\.RoleId` in `Core.Application/`, `Core.Infrastructure/` and `Core.Api/` (exclude `Persistence/Migrations/`).
**Allowed**: nowhere; the columns do not exist, so a hit means a stale concept re-introduced (for example a new tenant property or a user-level role).
**Grep 3**: in handlers, any `WorkspaceId` taken from the request body/route used to authorize (rather than to filter) without checking the caller's membership in that workspace (or `caller.IsPlatformAdmin`).
**Violation**: Any read of the tenant tree or the user mirrors for authorization or scoping; any workspace id from the request trusted without a membership check.
**Fix**: Use `caller.WorkspaceId` for "my current workspace", `IWorkspaceMembershipRepository.GetAsync(userId, workspaceId)` for "is X a member of W", `GetConnectedUserIdsAsync` for "people I can see".

---

### Rule 18 — Platform admin is `IsPlatformAdmin`, never role level 0

Role level 0 (the old SuperAdmin role) is retired: no role may have `Level <= 0`, and `role_level` claims are never 0. Platform powers come from `User.IsPlatformAdmin` / `CallerContext.IsPlatformAdmin`, independent of the workspace role.

**Grep 1**: `RoleLevel\s*(==|!=|<=|<)\s*0|Level\s*(==|<=)\s*0|SuperAdminRoleId` in `Core.Application/`, `Core.Infrastructure/`, `Core.Api/` (exclude `Persistence/Migrations/`).
**Grep 2**: role creation/update paths (`CreateRoleCommandHandler`, `UpdateRoleCommandHandler`, seeders) — confirm they reject `Level <= 0`.
**Grep 3**: handlers that let a non-platform caller act on another user (`UserScopeAuthorizer` and its callers) — confirm a platform-admin target can only be managed by a platform admin.
**Violation**: Any "is SuperAdmin" check expressed as a role level; any path that can create a Level-0 role; any path where a workspace Admin can modify a platform admin's identity.
**Not a violation**: level comparisons that express workspace hierarchy (`targetRole.Level <= caller.RoleLevel`, `Level <= 1` meaning "workspace Admin").

---

## Repository-Model Rules

These come from the root `CLAUDE.md` and the "Date/Time Conventions" section of `docs/backend/CLAUDE.md`.

---

### Rule 19 — Timestamps are UTC `DateTimeOffset`, never local time

Every timestamp is stored and transmitted in UTC; the frontend converts to local time.

**Grep**: `DateTime.Now|DateTime.Today|DateTime.UtcNow|DateTimeKind.Local` across non-test `.cs` files (exclude `Persistence/Migrations/`).
**Violation**: Any use of `DateTime.Now`/`DateTime.Today` (local time), and any new `DateTime` property or `DateTime.UtcNow` where the convention is `DateTimeOffset.UtcNow`. Date-only free-text fields (e.g. `User.DateOfBirth`, validated with `DateFormats.DateOnlyPattern`) are not timestamps and are not violations.
**Also check**: a DTO that formats a `DateTimeOffset` by hand instead of relying on `DateTimeOffsetFormatConverter` (`ddMMyyyy HH:mm:ss` UTC, registered once in `Program.cs`).
**Fix**: `DateTimeOffset.UtcNow`; remove the manual formatting.

---

### Rule 20 — The client stays out of the backend layers; nothing in the backend path needs npm

Hosting of `Core.Client` (static files, SPA fallback, dev proxy) belongs in `Core.Api` only (`Core.Api/Spa/`). `Core.Domain`, `Core.Application` and `Core.Infrastructure` never know the client exists, and `dotnet build`, `dotnet test` and `dotnet ef` must never need or start npm.

**Grep 1**: `Core.Client|wwwroot|SpaProxy|index.html|npm` in `Core.Domain/`, `Core.Application/`, `Core.Infrastructure/` and `Core.Test/` (`.cs` and `.csproj`).
**Grep 2**: `Exec`/`Command=` targets in every `.csproj`: any that runs `npm` must be bound to publish only (`AfterTargets="ComputeFilesToPublish"` in `Core.Api.csproj`), never to `Build`, `BeforeBuild` or the test project.
**Also check**: `Core.Client/docs/` and `Core.Client/.claude/` are not excluded in `.dockerignore` (Tailwind scans them; excluding them changes the CSS).
**Violation**: Any hit in Grep 1 outside `Core.Api`, any npm invocation reachable from build/test/ef, or a `.dockerignore` that excludes those two folders.
**Fix**: Move the hosting code to `Core.Api/Spa/`; bind the npm step to publish only.

---

## Report format

After completing all applicable checks, output a report in this exact structure:

```
# Architecture Audit Report

## Summary
X violation(s) found across Y rule(s). Z rule(s) passed cleanly.

## Violations

### [Rule N] <Rule Name>
**File**: `relative/path/to/file.cs` (line ~N)
**Issue**: One sentence describing what's wrong.
**Fix**: One sentence on how to correct it.

(repeat for each violation)

## Clean Rules
- Rule 1 ✓ — No throws in handlers
- Rule 2 ✓ — No direct claim reading
... (list only the rules with zero violations)

## Verdict
PASS — no violations found.
  — or —
FAIL — N violation(s) need to be addressed before merging.
```

Keep the report tight. One finding per violation. No padding.

---

## Scoping the audit

By default, audit the entire codebase. If the user asks to audit only a specific feature or recently changed files, scope your Grep patterns to those paths (e.g., `Core.Application/Features/Tickets/` for a new Expenses feature). When scoped, note clearly in the report that only a subset was checked.
