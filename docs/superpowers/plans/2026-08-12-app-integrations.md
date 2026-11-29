# App Integrations Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Remove the cosmetic per-user `Integration`/`UserIntegration` toggle feature and replace it with an app-wide, SuperAdmin-managed `AppIntegration` registry (immutable `Code`, editable display fields + an encrypted secret) that future features (e.g. a Cloudflare-backed file storage provider) can key off of.

**Architecture:** Clean Architecture, CQRS via MediatR, `Result`/`Result<T>` everywhere (never throw across layers). New rows only ever appear via EF `HasData` seed/migration — no create endpoint exists. A SuperAdmin-only in-handler check (`caller.RoleLevel != 0`) gates every write, mirroring `UpdateAppSettingsCommandHandler`. Secrets are encrypted at rest via ASP.NET Data Protection (same mechanism as `TotpSecretProtector`) and never serialized in plaintext.

**Tech Stack:** .NET / EF Core 9, PostgreSQL, MediatR, FluentValidation, ASP.NET Core Data Protection, ImageSharp (via the existing `IImageProcessor`), xUnit + Testcontainers.

## Global Constraints

- Every handler returns `Result`/`Result<T>` — never throw across layer boundaries.
- SuperAdmin-only access is checked **inside each handler** via `ICallerContextService` (`caller.RoleLevel != 0` → `Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can manage app integrations.")`) — not a `PermissionCatalog` policy.
- `AppIntegration.Code` is never a property on any command/query DTO — it can only be set by a migration's `HasData` seed.
- No POST (create) or DELETE (remove-row) endpoint for `/api/v1/integrations` itself — only migration/seed adds or removes a row.
- Secrets are encrypted at rest (`IAppIntegrationSecretProtector`) and never returned in plaintext — only a masked preview (`••••` + last 4 chars, or fewer bullet chars if the secret itself is ≤4 chars).
- All GUIDs for new seed data (none in this plan) must be stable; this plan seeds no real provider rows.
- EF migrations are always generated with `dotnet ef migrations add <Name> --project Core.Infrastructure --startup-project Core.Api` — never hand-written.
- New service registrations go in `AddApplication()`/`AddInfrastructure()` only — never `Program.cs`.
- Every timestamp is `DateTimeOffset.UtcNow` — never `DateTime.Now`.

---

### Task 1: Remove the per-user `Integration`/`UserIntegration` feature

**Files:**
- Delete: `Core.Domain/Identity/Integration.cs`
- Delete: `Core.Domain/Identity/UserIntegration.cs`
- Delete: `Core.Infrastructure/Persistence/Configurations/IntegrationConfiguration.cs`
- Delete: `Core.Infrastructure/Persistence/Configurations/UserIntegrationConfiguration.cs`
- Delete: `Core.Infrastructure/Persistence/Repositories/IntegrationRepository.cs`
- Delete: `Core.Application/Common/Interfaces/Repositories/IIntegrationRepository.cs`
- Delete: `Core.Application/Features/Account/Queries/GetMyIntegrations/GetMyIntegrationsQuery.cs`
- Delete: `Core.Application/Features/Account/Queries/GetMyIntegrations/GetMyIntegrationsQueryHandler.cs`
- Delete: `Core.Application/Features/Account/Commands/ToggleIntegration/ToggleIntegrationCommand.cs`
- Delete: `Core.Application/Features/Account/Commands/ToggleIntegration/ToggleIntegrationCommandHandler.cs`
- Delete: `Core.Test/AccountIntegrationsTests.cs`
- Delete: `bruno/account/get-integrations.bru`
- Delete: `bruno/account/toggle-integration.bru`
- Modify: `Core.Infrastructure/Persistence/CoreDbContext.cs`
- Modify: `Core.Application/Common/Interfaces/IApplicationDbContext.cs`
- Modify: `Core.Infrastructure/DependencyInjection.cs`
- Modify: `Core.Api/Controllers/AccountController.cs`
- Migration: new `RemoveUserIntegrations` migration under `Core.Infrastructure/Persistence/Migrations/`

**Interfaces:**
- Produces: a codebase with zero references to `Integration`/`UserIntegration`/`IIntegrationRepository`. Task 2 builds `AppIntegration` fresh — it does not reuse anything from this task.

- [ ] **Step 1: Delete the old feature's files**

```bash
git rm Core.Domain/Identity/Integration.cs
git rm Core.Domain/Identity/UserIntegration.cs
git rm Core.Infrastructure/Persistence/Configurations/IntegrationConfiguration.cs
git rm Core.Infrastructure/Persistence/Configurations/UserIntegrationConfiguration.cs
git rm Core.Infrastructure/Persistence/Repositories/IntegrationRepository.cs
git rm Core.Application/Common/Interfaces/Repositories/IIntegrationRepository.cs
git rm -r Core.Application/Features/Account/Queries/GetMyIntegrations
git rm -r Core.Application/Features/Account/Commands/ToggleIntegration
git rm Core.Test/AccountIntegrationsTests.cs
git rm bruno/account/get-integrations.bru
git rm bruno/account/toggle-integration.bru
```

- [ ] **Step 2: Remove the `Integration`/`UserIntegration` `DbSet`s and seed block from `CoreDbContext.cs`**

Delete these two lines (currently lines 37–38):

```csharp
    public DbSet<Integration> Integrations => Set<Integration>();
    public DbSet<UserIntegration> UserIntegrations => Set<UserIntegration>();
```

Delete this seed block from `SeedData` (currently lines 101–108):

```csharp
        // ── Integrations ─────────────────────────────────────────────────────────
        modelBuilder.Entity<Integration>().HasData(
            new Integration { Id = Guid.Parse("00000000-0000-0000-0000-000000001001"), Name = "GitHub",  Desc = "Connect your GitHub repositories",     Img = "/integrations/github.svg",  Type = "development" },
            new Integration { Id = Guid.Parse("00000000-0000-0000-0000-000000001002"), Name = "Slack",   Desc = "Real-time team messaging",              Img = "/integrations/slack.svg",   Type = "communication" },
            new Integration { Id = Guid.Parse("00000000-0000-0000-0000-000000001003"), Name = "Google",  Desc = "Google Workspace integration",          Img = "/integrations/google.svg",  Type = "productivity" },
            new Integration { Id = Guid.Parse("00000000-0000-0000-0000-000000001004"), Name = "Jira",    Desc = "Project and issue tracking",            Img = "/integrations/jira.svg",    Type = "project-management" },
            new Integration { Id = Guid.Parse("00000000-0000-0000-0000-000000001005"), Name = "Trello",  Desc = "Visual project boards",                 Img = "/integrations/trello.svg",  Type = "project-management" },
            new Integration { Id = Guid.Parse("00000000-0000-0000-0000-000000001006"), Name = "Notion",  Desc = "All-in-one workspace",                  Img = "/integrations/notion.svg",  Type = "productivity" });

```

- [ ] **Step 3: Remove the `Integration`/`UserIntegration` `DbSet`s from `IApplicationDbContext.cs`**

Delete these two lines:

```csharp
    DbSet<Integration> Integrations { get; }
    DbSet<UserIntegration> UserIntegrations { get; }
```

- [ ] **Step 4: Remove the repository registration from `DependencyInjection.cs`**

Delete this line:

```csharp
        services.AddScoped<IIntegrationRepository, IntegrationRepository>();
```

- [ ] **Step 5: Remove the two endpoints and their `using`s from `AccountController.cs`**

Delete this `using`:

```csharp
using Core.Application.Features.Account.Commands.ToggleIntegration;
```

Delete this `using`:

```csharp
using Core.Application.Features.Account.Queries.GetMyIntegrations;
```

Delete this block:

```csharp
    [HttpGet("integrations")]
    public async Task<IActionResult> GetIntegrations(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetMyIntegrationsQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPut("integrations/{integrationId:guid}")]
    public async Task<IActionResult> ToggleIntegration(Guid integrationId, ToggleIntegrationCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command with { IntegrationId = integrationId }, cancellationToken);
        return this.ToActionResult(result);
    }

```

- [ ] **Step 6: Build and fix any remaining compile errors**

Run: `dotnet build`
Expected: `Build succeeded.` — no remaining references to `Integration`/`UserIntegration`/`IIntegrationRepository`/`GetMyIntegrationsQuery`/`ToggleIntegrationCommand` anywhere in the solution.

- [ ] **Step 7: Generate the migration that drops the old tables**

Run: `dotnet ef migrations add RemoveUserIntegrations --project Core.Infrastructure --startup-project Core.Api`
Expected: a new migration file whose `Up` method contains two `migrationBuilder.DropTable` calls for `"UserIntegrations"` and `"Integrations"` (order matters — the FK-bearing table drops first, which EF handles automatically).

- [ ] **Step 8: Run the full test suite (requires Docker) to confirm nothing else depended on the removed feature**

Run: `dotnet test`
Expected: all tests pass except that `AccountIntegrationsTests` no longer exists (already deleted in Step 1) — no other test references the removed types.

- [ ] **Step 9: Commit**

```bash
git add -A
git commit -m "refactor: remove per-user Integration/UserIntegration toggle feature

Cosmetic scaffolding from Phase 8.8 with no consuming behavior — replaced by an
app-wide AppIntegration registry in the following tasks.

Co-Authored-By: Claude Sonnet 5 <noreply@anthropic.com>"
```

---

### Task 2: Add the `AppIntegration` domain entity, EF configuration, repository, and migration

**Files:**
- Create: `Core.Domain/Identity/AppIntegration.cs`
- Create: `Core.Infrastructure/Persistence/Configurations/AppIntegrationConfiguration.cs`
- Create: `Core.Application/Common/Interfaces/Repositories/IAppIntegrationRepository.cs`
- Create: `Core.Infrastructure/Persistence/Repositories/AppIntegrationRepository.cs`
- Modify: `Core.Infrastructure/Persistence/CoreDbContext.cs`
- Modify: `Core.Infrastructure/DependencyInjection.cs`
- Migration: new `AddAppIntegrations` migration

**Interfaces:**
- Produces: `AppIntegration` (`Id, Code, Name, Description, Img, Category, SecretEncrypted, IsEnabled` + `AuditableEntity`'s `CreatedAt/By, UpdatedAt/By`), `IAppIntegrationRepository` with `GetAllAsync`, `GetByIdAsync(Guid)`, `GetByCodeAsync(string)`, `SaveChangesAsync`. Task 4+ handlers consume this repository.

- [ ] **Step 1: Create the domain entity**

`Core.Domain/Identity/AppIntegration.cs`:

```csharp
using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// An app-wide, SuperAdmin-managed third-party provider config (e.g. Cloudflare for image
/// storage) — one row per provider, not per user. <see cref="Code"/> is the stable identity
/// application code keys off of; it is set only by a migration's <c>HasData</c> seed when the
/// feature that needs the provider ships, and is never accepted by any command/query DTO.
/// Every other field is SuperAdmin-editable via <c>IntegrationsController</c>.
/// </summary>
public sealed class AppIntegration : AuditableEntity
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string? Img { get; set; }
    public string Category { get; set; } = null!;

    /// <summary>Encrypted at rest via <c>IAppIntegrationSecretProtector</c> — never the plaintext value.</summary>
    public string? SecretEncrypted { get; set; }

    public bool IsEnabled { get; set; }
}
```

- [ ] **Step 2: Create the EF configuration**

`Core.Infrastructure/Persistence/Configurations/AppIntegrationConfiguration.cs`:

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class AppIntegrationConfiguration : IEntityTypeConfiguration<AppIntegration>
{
    public void Configure(EntityTypeBuilder<AppIntegration> builder)
    {
        builder.ToTable("AppIntegrations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Code).IsRequired().HasMaxLength(100);
        builder.HasIndex(x => x.Code).IsUnique();

        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Img).HasMaxLength(500);
        builder.Property(x => x.IsEnabled).IsRequired();

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.CreatedBy);
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.UpdatedBy);
    }
}
```

- [ ] **Step 3: Add the `DbSet` to `CoreDbContext.cs`**

Add this line immediately after the `AppSettings` `DbSet` line:

```csharp
    public DbSet<AppIntegration> AppIntegrations => Set<AppIntegration>();
```

Do **not** add any `HasData` seed for `AppIntegration` — this plan intentionally ships an empty table; the first real provider row ships with its own future feature.

- [ ] **Step 4: Create the repository interface**

`Core.Application/Common/Interfaces/Repositories/IAppIntegrationRepository.cs`:

```csharp
using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IAppIntegrationRepository
{
    Task<List<AppIntegration>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Tracked (not <c>AsNoTracking</c>) — callers that mutate and save use this.</summary>
    Task<AppIntegration?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Looked up by the immutable <see cref="AppIntegration.Code"/> — used by
    /// <c>IAppIntegrationSettingsProvider</c> at runtime, never by an admin-facing handler.</summary>
    Task<AppIntegration?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

- [ ] **Step 5: Create the repository implementation**

`Core.Infrastructure/Persistence/Repositories/AppIntegrationRepository.cs`:

```csharp
using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class AppIntegrationRepository(CoreDbContext dbContext) : IAppIntegrationRepository
{
    public Task<List<AppIntegration>> GetAllAsync(CancellationToken cancellationToken = default) =>
        dbContext.AppIntegrations.AsNoTracking().OrderBy(i => i.Name).ToListAsync(cancellationToken);

    public Task<AppIntegration?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.AppIntegrations.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public Task<AppIntegration?> GetByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        dbContext.AppIntegrations.AsNoTracking().FirstOrDefaultAsync(i => i.Code == code, cancellationToken);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
```

- [ ] **Step 6: Register the repository in `DependencyInjection.cs`**

Add this line next to the other repository registrations (e.g. right after `services.AddScoped<IAppSettingsRepository, AppSettingsRepository>();`):

```csharp
        services.AddScoped<IAppIntegrationRepository, AppIntegrationRepository>();
```

- [ ] **Step 7: Build**

Run: `dotnet build`
Expected: `Build succeeded.`

- [ ] **Step 8: Generate the migration that creates the new table**

Run: `dotnet ef migrations add AddAppIntegrations --project Core.Infrastructure --startup-project Core.Api`
Expected: a new migration file whose `Up` method contains a single `migrationBuilder.CreateTable(name: "AppIntegrations", ...)` with a unique index on `Code`, and **no** `InsertData` call (no seed rows).

- [ ] **Step 9: Commit**

```bash
git add -A
git commit -m "feat: add AppIntegration entity, repository, and migration

Core.Domain/Identity/AppIntegration.cs
Core.Infrastructure/Persistence/Configurations/AppIntegrationConfiguration.cs
Core.Application/Common/Interfaces/Repositories/IAppIntegrationRepository.cs
Core.Infrastructure/Persistence/Repositories/AppIntegrationRepository.cs

Co-Authored-By: Claude Sonnet 5 <noreply@anthropic.com>"
```

---

### Task 3: Add the secret protector

**Files:**
- Create: `Core.Application/Common/Interfaces/IAppIntegrationSecretProtector.cs`
- Create: `Core.Infrastructure/Identity/AppIntegrationSecretProtector.cs`
- Modify: `Core.Infrastructure/DependencyInjection.cs`
- Test: `Core.Test/AppIntegrationsTests.cs` (new file)

**Interfaces:**
- Consumes: nothing from earlier tasks.
- Produces: `IAppIntegrationSecretProtector` with `string Encrypt(string plaintextSecret)` / `string Decrypt(string encryptedSecret)`. Tasks 4–8 consume this.

- [ ] **Step 1: Write the failing test**

`Core.Test/AppIntegrationsTests.cs` (new file):

```csharp
using Core.Application.Common.Interfaces;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

[Collection("Integration")]
public sealed class AppIntegrationsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    [Fact]
    public async Task AppIntegrationSecretProtector_round_trips_a_plaintext_secret()
    {
        await using var ctx = AsAnon();
        var protector = ctx.Get<IAppIntegrationSecretProtector>();

        var encrypted = protector.Encrypt("cf-real-token-abcd");
        var decrypted = protector.Decrypt(encrypted);

        Assert.NotEqual("cf-real-token-abcd", encrypted);
        Assert.Equal("cf-real-token-abcd", decrypted);
    }
}
```

- [ ] **Step 2: Run the test to verify it fails**

Run: `dotnet test Core.Test --filter "FullyQualifiedName~AppIntegrationSecretProtector_round_trips_a_plaintext_secret"`
Expected: FAIL — `IAppIntegrationSecretProtector` does not exist, compile error.

- [ ] **Step 3: Create the interface**

`Core.Application/Common/Interfaces/IAppIntegrationSecretProtector.cs`:

```csharp
namespace Core.Application.Common.Interfaces;

/// <summary>
/// Encrypts/decrypts <see cref="Domain.Identity.AppIntegration.SecretEncrypted"/> at rest —
/// same Data Protection mechanism as <c>ITotpSecretProtector</c>, distinct purpose string so
/// the two key spaces never collide.
/// </summary>
public interface IAppIntegrationSecretProtector
{
    string Encrypt(string plaintextSecret);
    string Decrypt(string encryptedSecret);
}
```

- [ ] **Step 4: Create the implementation**

`Core.Infrastructure/Identity/AppIntegrationSecretProtector.cs`:

```csharp
using Microsoft.AspNetCore.DataProtection;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Identity;

public sealed class AppIntegrationSecretProtector : IAppIntegrationSecretProtector
{
    private readonly IDataProtector _protector;

    public AppIntegrationSecretProtector(IDataProtectionProvider dataProtectionProvider)
    {
        // NOTE: this purpose string is a Data Protection key-derivation input, not just a
        // label — changing it would make every already-encrypted SecretEncrypted value
        // undecryptable. Never change it once a real secret has been stored under it.
        _protector = dataProtectionProvider.CreateProtector("Core.Infrastructure.Identity.AppIntegrationSecret.v1");
    }

    public string Encrypt(string plaintextSecret) => _protector.Protect(plaintextSecret);

    public string Decrypt(string encryptedSecret) => _protector.Unprotect(encryptedSecret);
}
```

- [ ] **Step 5: Register it in `DependencyInjection.cs`**

Add this line next to `services.AddScoped<ITotpSecretProtector, TotpSecretProtector>();`:

```csharp
        services.AddScoped<IAppIntegrationSecretProtector, AppIntegrationSecretProtector>();
```

- [ ] **Step 6: Run the test to verify it passes**

Run: `dotnet test Core.Test --filter "FullyQualifiedName~AppIntegrationSecretProtector_round_trips_a_plaintext_secret"`
Expected: PASS

- [ ] **Step 7: Commit**

```bash
git add -A
git commit -m "feat: add AppIntegrationSecretProtector for encrypting integration secrets at rest

Co-Authored-By: Claude Sonnet 5 <noreply@anthropic.com>"
```

---

### Task 4: `GetAppIntegrationsQuery` + handler + controller

**Files:**
- Create: `Core.Application/Features/Integrations/AppIntegrationMapper.cs`
- Create: `Core.Application/Features/Integrations/Queries/GetAppIntegrations/GetAppIntegrationsQuery.cs`
- Create: `Core.Application/Features/Integrations/Queries/GetAppIntegrations/GetAppIntegrationsQueryHandler.cs`
- Create: `Core.Api/Controllers/IntegrationsController.cs`
- Test: `Core.Test/AppIntegrationsTests.cs` (append)

**Interfaces:**
- Consumes: `IAppIntegrationRepository.GetAllAsync` (Task 2), `IAppIntegrationSecretProtector` (Task 3), `ICallerContextService.GetAsync` → `CallerContext.RoleLevel`.
- Produces: `AppIntegrationResponse(Guid Id, string Code, string Name, string Description, string? Img, string Category, bool IsEnabled, string? SecretMasked)`, `AppIntegrationMapper.ToResponse(AppIntegration, IAppIntegrationSecretProtector) : AppIntegrationResponse`, `GetAppIntegrationsQuery : IQuery<IReadOnlyList<AppIntegrationResponse>>`. Tasks 5–7 reuse `AppIntegrationMapper.ToResponse` and the `IntegrationsController` class (adding actions to it).

- [ ] **Step 1: Write the failing tests**

Append to `Core.Test/AppIntegrationsTests.cs` (add these `using`s at the top, then the two `[Fact]`s and helpers inside the class body):

```csharp
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.Integrations.Queries.GetAppIntegrations;
using Core.Domain.Identity;
```

```csharp
    [Fact]
    public async Task GetAppIntegrations_non_superadmin_returns_forbidden()
    {
        var email = $"ai-{Uid()}@test.local";
        await using var regCtx = AsAnon();
        var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1!", "Regular User", null));
        Assert.True(reg.IsSuccess);

        await using var ctx = As(reg.Value!, email);
        var result = await ctx.Sender.Send(new GetAppIntegrationsQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Forbidden", result.Error.Code);
    }

    [Fact]
    public async Task GetAppIntegrations_superadmin_sees_a_row_seeded_directly_in_the_database()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integrationId = await SeedIntegrationAsync();

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new GetAppIntegrationsQuery());

        Assert.True(result.IsSuccess, result.Error?.Message);
        var found = result.Value!.Single(i => i.Id == integrationId);
        Assert.Equal("Test Provider", found.Name);
        Assert.False(found.IsEnabled);
        Assert.Null(found.SecretMasked);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<User> SeedSuperAdminAsync()
    {
        var superAdminId = Guid.NewGuid();
        var superAdmin = new User
        {
            Id = superAdminId, Email = $"sa-{Uid()}@test.local", FirstName = "SA",
            PasswordHash = "x", RoleId = SuperAdminRoleId, TenantId = null, IsActive = true,
            Mfa = new MfaSettings { UserId = superAdminId },
            Notifications = new NotificationSettings { UserId = superAdminId },
        };

        await using var db = SeedDb();
        db.Users.Add(superAdmin);
        await db.SaveChangesAsync();

        return superAdmin;
    }

    private async Task<Guid> SeedIntegrationAsync(string? code = null, bool isEnabled = false, string? secretEncrypted = null)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.AppIntegrations.Add(new AppIntegration
        {
            Id = id,
            Code = code ?? $"test-provider-{Uid()}",
            Name = "Test Provider",
            Description = "A seeded test integration",
            Category = "Testing",
            IsEnabled = isEnabled,
            SecretEncrypted = secretEncrypted
        });
        await db.SaveChangesAsync();
        return id;
    }
```

- [ ] **Step 2: Run the tests to verify they fail**

Run: `dotnet test Core.Test --filter "FullyQualifiedName~GetAppIntegrations"`
Expected: FAIL — `GetAppIntegrationsQuery` does not exist, compile error.

- [ ] **Step 3: Create the response DTO, mapper, query, and handler**

`Core.Application/Features/Integrations/AppIntegrationMapper.cs`:

```csharp
using Core.Application.Common.Interfaces;
using Core.Application.Features.Integrations.Queries.GetAppIntegrations;
using Core.Domain.Identity;

namespace Core.Application.Features.Integrations;

/// <summary>
/// Shared response projection for every <c>AppIntegration</c>-returning handler — keeps the
/// secret-masking rule in exactly one place.
/// </summary>
internal static class AppIntegrationMapper
{
    public static AppIntegrationResponse ToResponse(AppIntegration entity, IAppIntegrationSecretProtector secretProtector)
    {
        string? maskedSecret = null;

        if (!string.IsNullOrEmpty(entity.SecretEncrypted))
        {
            var plaintext = secretProtector.Decrypt(entity.SecretEncrypted);
            maskedSecret = plaintext.Length <= 4
                ? new string('•', plaintext.Length)
                : $"••••{plaintext[^4..]}";
        }

        return new AppIntegrationResponse(
            entity.Id,
            entity.Code,
            entity.Name,
            entity.Description,
            entity.Img,
            entity.Category,
            entity.IsEnabled,
            maskedSecret);
    }
}
```

`Core.Application/Features/Integrations/Queries/GetAppIntegrations/GetAppIntegrationsQuery.cs`:

```csharp
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Integrations.Queries.GetAppIntegrations;

public sealed record GetAppIntegrationsQuery : IQuery<IReadOnlyList<AppIntegrationResponse>>;

public sealed record AppIntegrationResponse(
    Guid Id,
    string Code,
    string Name,
    string Description,
    string? Img,
    string Category,
    bool IsEnabled,
    string? SecretMasked);
```

`Core.Application/Features/Integrations/Queries/GetAppIntegrations/GetAppIntegrationsQueryHandler.cs`:

```csharp
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Integrations.Queries.GetAppIntegrations;

public sealed class GetAppIntegrationsQueryHandler(
    ICallerContextService callerContextService,
    IAppIntegrationRepository appIntegrationRepository,
    IAppIntegrationSecretProtector secretProtector) : IRequestHandler<GetAppIntegrationsQuery, Result<IReadOnlyList<AppIntegrationResponse>>>
{
    public async Task<Result<IReadOnlyList<AppIntegrationResponse>>> Handle(GetAppIntegrationsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<AppIntegrationResponse>>.Failure(callerResult.Error);

        if (callerResult.Value!.RoleLevel != 0)
            return Result<IReadOnlyList<AppIntegrationResponse>>.Failure(
                Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can manage app integrations."));

        var integrations = await appIntegrationRepository.GetAllAsync(cancellationToken);

        IReadOnlyList<AppIntegrationResponse> response = integrations
            .Select(i => AppIntegrationMapper.ToResponse(i, secretProtector))
            .ToList();

        return Result<IReadOnlyList<AppIntegrationResponse>>.Success(response);
    }
}
```

- [ ] **Step 4: Create the controller**

`Core.Api/Controllers/IntegrationsController.cs`:

```csharp
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Integrations.Queries.GetAppIntegrations;

namespace Core.Api.Controllers;

/// <summary>
/// App-wide, SuperAdmin-only third-party provider registry (see
/// docs/superpowers/specs/2026-08-12-app-integrations-design.md). Every action here is gated
/// in its handler by <c>caller.RoleLevel != 0</c> — not a <c>PermissionCatalog</c> policy —
/// because these rows carry live credentials for the whole app.
/// </summary>
[ApiController]
[Route("api/v1/integrations")]
[Authorize]
public sealed class IntegrationsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetAppIntegrationsQuery(), cancellationToken);
        return this.ToActionResult(result);
    }
}
```

- [ ] **Step 5: Run the tests to verify they pass**

Run: `dotnet test Core.Test --filter "FullyQualifiedName~GetAppIntegrations"`
Expected: PASS

- [ ] **Step 6: Commit**

```bash
git add -A
git commit -m "feat: add GetAppIntegrationsQuery and IntegrationsController

Co-Authored-By: Claude Sonnet 5 <noreply@anthropic.com>"
```

---

### Task 5: `UpdateAppIntegrationCommand` + handler + validator + controller endpoint

**Files:**
- Create: `Core.Application/Features/Integrations/Commands/UpdateAppIntegration/UpdateAppIntegrationCommand.cs`
- Create: `Core.Application/Features/Integrations/Commands/UpdateAppIntegration/UpdateAppIntegrationCommandValidator.cs`
- Create: `Core.Application/Features/Integrations/Commands/UpdateAppIntegration/UpdateAppIntegrationCommandHandler.cs`
- Modify: `Core.Api/Controllers/IntegrationsController.cs`
- Test: `Core.Test/AppIntegrationsTests.cs` (append)

**Interfaces:**
- Consumes: `IAppIntegrationRepository.GetByIdAsync`/`SaveChangesAsync` (Task 2), `IAppIntegrationSecretProtector.Encrypt` (Task 3), `AppIntegrationMapper.ToResponse` (Task 4), `SeedSuperAdminAsync`/`SeedIntegrationAsync` test helpers (Task 4).
- Produces: `UpdateAppIntegrationCommand(Guid Id, string? Name, string? Description, string? Category, bool? IsEnabled, string? Secret) : ICommand<AppIntegrationResponse>`.

- [ ] **Step 1: Write the failing tests**

Add this `using` to `Core.Test/AppIntegrationsTests.cs`:

```csharp
using Core.Application.Features.Integrations.Commands.UpdateAppIntegration;
```

Append these `[Fact]`s inside the class body:

```csharp
    [Fact]
    public async Task UpdateAppIntegration_non_superadmin_returns_forbidden()
    {
        var integrationId = await SeedIntegrationAsync();
        var email = $"ai-{Uid()}@test.local";
        await using var regCtx = AsAnon();
        var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1!", "Regular User", null));
        Assert.True(reg.IsSuccess);

        await using var ctx = As(reg.Value!, email);
        var result = await ctx.Sender.Send(new UpdateAppIntegrationCommand(integrationId, "New Name", null, null, null, null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Forbidden", result.Error.Code);
    }

    [Fact]
    public async Task UpdateAppIntegration_unknown_id_returns_not_found()
    {
        var superAdmin = await SeedSuperAdminAsync();

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new UpdateAppIntegrationCommand(Guid.NewGuid(), "New Name", null, null, null, null));

        Assert.False(result.IsSuccess);
        Assert.Equal("AppIntegration.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task UpdateAppIntegration_superadmin_can_edit_fields_and_set_a_secret()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integrationId = await SeedIntegrationAsync();

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var update = await ctx.Sender.Send(new UpdateAppIntegrationCommand(
            integrationId, "Cloudflare", "Image storage & delivery", "ImageStorage", true, "super-secret-token-1234"));

        Assert.True(update.IsSuccess, update.Error?.Message);
        Assert.Equal("Cloudflare", update.Value!.Name);
        Assert.Equal("Image storage & delivery", update.Value.Description);
        Assert.Equal("ImageStorage", update.Value.Category);
        Assert.True(update.Value.IsEnabled);
        Assert.Equal("••••1234", update.Value.SecretMasked);

        await using var readCtx = As(superAdmin.Id, superAdmin.Email);
        var read = await readCtx.Sender.Send(new GetAppIntegrationsQuery());
        var found = read.Value!.Single(i => i.Id == integrationId);
        Assert.Equal("Cloudflare", found.Name);
        Assert.Equal("••••1234", found.SecretMasked);
    }

    [Fact]
    public async Task UpdateAppIntegration_omitting_secret_leaves_the_previously_stored_secret_unchanged()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integrationId = await SeedIntegrationAsync();

        await using var firstCtx = As(superAdmin.Id, superAdmin.Email);
        var first = await firstCtx.Sender.Send(new UpdateAppIntegrationCommand(
            integrationId, null, null, null, null, "original-secret-9999"));
        Assert.True(first.IsSuccess, first.Error?.Message);
        Assert.Equal("••••9999", first.Value!.SecretMasked);

        await using var secondCtx = As(superAdmin.Id, superAdmin.Email);
        var second = await secondCtx.Sender.Send(new UpdateAppIntegrationCommand(
            integrationId, "Renamed Only", null, null, null, null));

        Assert.True(second.IsSuccess, second.Error?.Message);
        Assert.Equal("Renamed Only", second.Value!.Name);
        Assert.Equal("••••9999", second.Value.SecretMasked);
    }

    [Fact]
    public async Task UpdateAppIntegration_never_changes_the_seeded_code()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integrationId = await SeedIntegrationAsync(code: "immutable-code");

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var update = await ctx.Sender.Send(new UpdateAppIntegrationCommand(
            integrationId, "New Name", "New Description", "NewCategory", true, "secret-0000"));

        Assert.True(update.IsSuccess, update.Error?.Message);
        Assert.Equal("immutable-code", update.Value!.Code);
    }
```

- [ ] **Step 2: Run the tests to verify they fail**

Run: `dotnet test Core.Test --filter "FullyQualifiedName~UpdateAppIntegration"`
Expected: FAIL — `UpdateAppIntegrationCommand` does not exist, compile error.

- [ ] **Step 3: Create the command, validator, and handler**

`Core.Application/Features/Integrations/Commands/UpdateAppIntegration/UpdateAppIntegrationCommand.cs`:

```csharp
using Core.Application.Common.Cqrs;
using Core.Application.Features.Integrations.Queries.GetAppIntegrations;

namespace Core.Application.Features.Integrations.Commands.UpdateAppIntegration;

/// <summary>
/// Every field except <see cref="Id"/> is optional — omitted (<c>null</c>) fields are left
/// untouched, matching the patch-style convention used by <c>UpdatePhoneNumberCommand</c>.
/// There is no <c>Code</c> property here by design — it can never be changed via this command.
/// </summary>
public sealed record UpdateAppIntegrationCommand(
    Guid Id,
    string? Name,
    string? Description,
    string? Category,
    bool? IsEnabled,
    string? Secret) : ICommand<AppIntegrationResponse>;
```

`Core.Application/Features/Integrations/Commands/UpdateAppIntegration/UpdateAppIntegrationCommandValidator.cs`:

```csharp
using FluentValidation;

namespace Core.Application.Features.Integrations.Commands.UpdateAppIntegration;

public sealed class UpdateAppIntegrationCommandValidator : AbstractValidator<UpdateAppIntegrationCommand>
{
    public UpdateAppIntegrationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Id is required");

        RuleFor(x => x.Name)
            .MaximumLength(200).When(x => x.Name is not null)
            .WithMessage("Name must be at most 200 characters");

        RuleFor(x => x.Description)
            .MaximumLength(1000).When(x => x.Description is not null)
            .WithMessage("Description must be at most 1000 characters");

        RuleFor(x => x.Category)
            .MaximumLength(100).When(x => x.Category is not null)
            .WithMessage("Category must be at most 100 characters");

        RuleFor(x => x.Secret)
            .MaximumLength(2000).When(x => x.Secret is not null)
            .WithMessage("Secret must be at most 2000 characters");
    }
}
```

`Core.Application/Features/Integrations/Commands/UpdateAppIntegration/UpdateAppIntegrationCommandHandler.cs`:

```csharp
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Integrations.Commands.UpdateAppIntegration;

public sealed class UpdateAppIntegrationCommandHandler(
    ICallerContextService callerContextService,
    IAppIntegrationRepository appIntegrationRepository,
    IAppIntegrationSecretProtector secretProtector,
    ILogger<UpdateAppIntegrationCommandHandler> logger) : IRequestHandler<UpdateAppIntegrationCommand, Result<Queries.GetAppIntegrations.AppIntegrationResponse>>
{
    public async Task<Result<Queries.GetAppIntegrations.AppIntegrationResponse>> Handle(UpdateAppIntegrationCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<Queries.GetAppIntegrations.AppIntegrationResponse>.Failure(callerResult.Error);

        if (callerResult.Value!.RoleLevel != 0)
        {
            logger.LogWarning("UpdateAppIntegration denied for UserId={UserId} — caller is not SuperAdmin", callerResult.Value.UserId);
            return Result<Queries.GetAppIntegrations.AppIntegrationResponse>.Failure(
                Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can manage app integrations."));
        }

        var integration = await appIntegrationRepository.GetByIdAsync(request.Id, cancellationToken);
        if (integration is null)
            return Result<Queries.GetAppIntegrations.AppIntegrationResponse>.Failure(
                Error.NotFound("AppIntegration.NotFound", "Integration not found."));

        if (request.Name is not null) integration.Name = request.Name;
        if (request.Description is not null) integration.Description = request.Description;
        if (request.Category is not null) integration.Category = request.Category;
        if (request.IsEnabled is not null) integration.IsEnabled = request.IsEnabled.Value;
        if (request.Secret is not null) integration.SecretEncrypted = secretProtector.Encrypt(request.Secret);

        await appIntegrationRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "App integration updated — Id={Id} Code={Code} by UserId={UserId}",
            integration.Id, integration.Code, callerResult.Value.UserId);

        return Result<Queries.GetAppIntegrations.AppIntegrationResponse>.Success(
            AppIntegrationMapper.ToResponse(integration, secretProtector));
    }
}
```

- [ ] **Step 4: Add the PUT endpoint to the controller**

Add this `using` to `Core.Api/Controllers/IntegrationsController.cs`:

```csharp
using Core.Application.Features.Integrations.Commands.UpdateAppIntegration;
```

Add this action inside the class:

```csharp
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateAppIntegrationCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command with { Id = id }, cancellationToken);
        return this.ToActionResult(result);
    }
```

- [ ] **Step 5: Run the tests to verify they pass**

Run: `dotnet test Core.Test --filter "FullyQualifiedName~UpdateAppIntegration"`
Expected: PASS

- [ ] **Step 6: Commit**

```bash
git add -A
git commit -m "feat: add UpdateAppIntegrationCommand — SuperAdmin can edit fields and rotate the secret

Co-Authored-By: Claude Sonnet 5 <noreply@anthropic.com>"
```

---

### Task 6: `UploadAppIntegrationIconCommand` + handler + validator + controller endpoint

**Files:**
- Create: `Core.Application/Features/Integrations/Commands/UploadAppIntegrationIcon/UploadAppIntegrationIconCommand.cs`
- Create: `Core.Application/Features/Integrations/Commands/UploadAppIntegrationIcon/UploadAppIntegrationIconCommandValidator.cs`
- Create: `Core.Application/Features/Integrations/Commands/UploadAppIntegrationIcon/UploadAppIntegrationIconCommandHandler.cs`
- Modify: `Core.Api/Controllers/IntegrationsController.cs`
- Test: `Core.Test/AppIntegrationsTests.cs` (append)

**Interfaces:**
- Consumes: `IImageProcessor.ProcessAvatarAsync`, `IFileStorageService.UploadAsync`/`DeleteAsync`, `IAppIntegrationRepository.GetByIdAsync`/`SaveChangesAsync`.
- Produces: `UploadAppIntegrationIconCommand(Guid Id, Stream FileStream, string ContentType, long FileLength) : ICommand<string>` (returns the icon URL).

- [ ] **Step 1: Write the failing tests**

Add these `using`s to `Core.Test/AppIntegrationsTests.cs`:

```csharp
using Core.Application.Features.Integrations.Commands.UploadAppIntegrationIcon;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
```

Append these `[Fact]`s and the helper inside the class body:

```csharp
    [Fact]
    public async Task UploadIcon_non_superadmin_returns_forbidden()
    {
        var integrationId = await SeedIntegrationAsync();
        var email = $"ai-{Uid()}@test.local";
        await using var regCtx = AsAnon();
        var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1!", "Regular User", null));
        Assert.True(reg.IsSuccess);

        await using var stream = await JpegStreamAsync();
        await using var ctx = As(reg.Value!, email);
        var result = await ctx.Sender.Send(new UploadAppIntegrationIconCommand(integrationId, stream, "image/jpeg", stream.Length));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Forbidden", result.Error.Code);
    }

    [Fact]
    public async Task UploadIcon_superadmin_stores_the_processed_image_url_on_the_integration()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integrationId = await SeedIntegrationAsync();

        await using var stream = await JpegStreamAsync();
        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new UploadAppIntegrationIconCommand(integrationId, stream, "image/jpeg", stream.Length));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.NotEmpty(result.Value!);

        await using var verify = SeedDb();
        var stored = await verify.AppIntegrations.FindAsync(integrationId);
        Assert.Equal(result.Value, stored!.Img);
    }

    [Fact]
    public async Task UploadIcon_unknown_id_returns_not_found()
    {
        var superAdmin = await SeedSuperAdminAsync();

        await using var stream = await JpegStreamAsync();
        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new UploadAppIntegrationIconCommand(Guid.NewGuid(), stream, "image/jpeg", stream.Length));

        Assert.False(result.IsSuccess);
        Assert.Equal("AppIntegration.NotFound", result.Error.Code);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static async Task<MemoryStream> JpegStreamAsync()
    {
        var ms = new MemoryStream();
        using var img = new Image<Rgb24>(10, 10);
        await img.SaveAsJpegAsync(ms);
        ms.Position = 0;
        return ms;
    }
```

- [ ] **Step 2: Run the tests to verify they fail**

Run: `dotnet test Core.Test --filter "FullyQualifiedName~UploadIcon"`
Expected: FAIL — `UploadAppIntegrationIconCommand` does not exist, compile error.

- [ ] **Step 3: Create the command, validator, and handler**

`Core.Application/Features/Integrations/Commands/UploadAppIntegrationIcon/UploadAppIntegrationIconCommand.cs`:

```csharp
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Integrations.Commands.UploadAppIntegrationIcon;

public sealed record UploadAppIntegrationIconCommand(
    Guid Id,
    Stream FileStream,
    string ContentType,
    long FileLength) : ICommand<string>;
```

`Core.Application/Features/Integrations/Commands/UploadAppIntegrationIcon/UploadAppIntegrationIconCommandValidator.cs`:

```csharp
using FluentValidation;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;

namespace Core.Application.Features.Integrations.Commands.UploadAppIntegrationIcon;

public sealed class UploadAppIntegrationIconCommandValidator : AbstractValidator<UploadAppIntegrationIconCommand>
{
    public UploadAppIntegrationIconCommandValidator(IOptions<ImageProcessingOptions> options)
    {
        var policy = options.Value;

        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Id is required.");

        RuleFor(x => x.FileLength)
            .GreaterThan(0).WithMessage("File cannot be empty.")
            .LessThanOrEqualTo(policy.MaxFileSizeBytes)
            .WithMessage($"File must not exceed {policy.MaxFileSizeBytes / 1_048_576} MB.");

        RuleFor(x => x.ContentType)
            .NotEmpty().WithMessage("Content type is required.")
            .Must(ct => policy.AllowedMimeTypes.Contains(ct))
            .WithMessage($"Allowed types: {string.Join(", ", policy.AllowedMimeTypes)}.");
    }
}
```

`Core.Application/Features/Integrations/Commands/UploadAppIntegrationIcon/UploadAppIntegrationIconCommandHandler.cs`:

```csharp
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Integrations.Commands.UploadAppIntegrationIcon;

public sealed class UploadAppIntegrationIconCommandHandler(
    ICallerContextService callerContextService,
    IAppIntegrationRepository appIntegrationRepository,
    IImageProcessor imageProcessor,
    IFileStorageService fileStorageService,
    ILogger<UploadAppIntegrationIconCommandHandler> logger) : IRequestHandler<UploadAppIntegrationIconCommand, Result<string>>
{
    public async Task<Result<string>> Handle(UploadAppIntegrationIconCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<string>.Failure(callerResult.Error);

        if (callerResult.Value!.RoleLevel != 0)
            return Result<string>.Failure(Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can manage app integrations."));

        var integration = await appIntegrationRepository.GetByIdAsync(request.Id, cancellationToken);
        if (integration is null)
            return Result<string>.Failure(Error.NotFound("AppIntegration.NotFound", "Integration not found."));

        if (integration.Img is not null)
            await fileStorageService.DeleteAsync(integration.Img, cancellationToken);

        var processResult = await imageProcessor.ProcessAvatarAsync(request.FileStream, request.ContentType, cancellationToken);
        if (!processResult.IsSuccess)
        {
            logger.LogWarning("Integration icon rejected — Id={Id} Reason={Reason}", request.Id, processResult.Error.Message);
            return Result<string>.Failure(processResult.Error);
        }
        var processed = processResult.Value!;

        var fileName = $"integration_{request.Id:N}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}.webp";
        var url = await fileStorageService.UploadAsync(processed, fileName, "image/webp", cancellationToken);

        integration.Img = url;
        await appIntegrationRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Integration icon uploaded — Id={Id} Url={Url}", request.Id, url);

        return Result<string>.Success(url);
    }
}
```

- [ ] **Step 4: Add the POST endpoint to the controller**

Add this `using` to `Core.Api/Controllers/IntegrationsController.cs`:

```csharp
using Core.Application.Features.Integrations.Commands.UploadAppIntegrationIcon;
```

Add this action inside the class:

```csharp
    [HttpPost("{id:guid}/icon")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadIcon(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        var result = await mediator.Send(new UploadAppIntegrationIconCommand(id, stream, file.ContentType, file.Length), cancellationToken);
        return this.ToActionResult(result);
    }
```

This requires `using Microsoft.AspNetCore.Http;` for `IFormFile` — add it if not already present via another using.

- [ ] **Step 5: Run the tests to verify they pass**

Run: `dotnet test Core.Test --filter "FullyQualifiedName~UploadIcon"`
Expected: PASS

- [ ] **Step 6: Commit**

```bash
git add -A
git commit -m "feat: add UploadAppIntegrationIconCommand — SuperAdmin can upload a provider icon

Co-Authored-By: Claude Sonnet 5 <noreply@anthropic.com>"
```

---

### Task 7: `DeleteAppIntegrationIconCommand` + handler + controller endpoint

**Files:**
- Create: `Core.Application/Features/Integrations/Commands/DeleteAppIntegrationIcon/DeleteAppIntegrationIconCommand.cs`
- Create: `Core.Application/Features/Integrations/Commands/DeleteAppIntegrationIcon/DeleteAppIntegrationIconCommandHandler.cs`
- Modify: `Core.Api/Controllers/IntegrationsController.cs`
- Test: `Core.Test/AppIntegrationsTests.cs` (append)

**Interfaces:**
- Consumes: `IFileStorageService.DeleteAsync`, `IAppIntegrationRepository.GetByIdAsync`/`SaveChangesAsync`, `UploadAppIntegrationIconCommand` (Task 6, used by the test to set up an icon first).
- Produces: `DeleteAppIntegrationIconCommand(Guid Id) : ICommand`.

- [ ] **Step 1: Write the failing tests**

Add this `using` to `Core.Test/AppIntegrationsTests.cs`:

```csharp
using Core.Application.Features.Integrations.Commands.DeleteAppIntegrationIcon;
```

Append these `[Fact]`s inside the class body:

```csharp
    [Fact]
    public async Task DeleteIcon_non_superadmin_returns_forbidden()
    {
        var integrationId = await SeedIntegrationAsync();
        var email = $"ai-{Uid()}@test.local";
        await using var regCtx = AsAnon();
        var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1!", "Regular User", null));
        Assert.True(reg.IsSuccess);

        await using var ctx = As(reg.Value!, email);
        var result = await ctx.Sender.Send(new DeleteAppIntegrationIconCommand(integrationId));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Forbidden", result.Error.Code);
    }

    [Fact]
    public async Task DeleteIcon_superadmin_clears_the_stored_icon_url()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integrationId = await SeedIntegrationAsync();

        await using var stream = await JpegStreamAsync();
        await using var uploadCtx = As(superAdmin.Id, superAdmin.Email);
        var upload = await uploadCtx.Sender.Send(new UploadAppIntegrationIconCommand(integrationId, stream, "image/jpeg", stream.Length));
        Assert.True(upload.IsSuccess, upload.Error?.Message);

        await using var deleteCtx = As(superAdmin.Id, superAdmin.Email);
        var result = await deleteCtx.Sender.Send(new DeleteAppIntegrationIconCommand(integrationId));

        Assert.True(result.IsSuccess, result.Error?.Message);

        await using var verify = SeedDb();
        var stored = await verify.AppIntegrations.FindAsync(integrationId);
        Assert.Null(stored!.Img);
    }

    [Fact]
    public async Task DeleteIcon_when_no_icon_is_set_is_a_no_op_success()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integrationId = await SeedIntegrationAsync();

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new DeleteAppIntegrationIconCommand(integrationId));

        Assert.True(result.IsSuccess);
    }
```

This test file needs `using Core.Application.Features.Integrations.Commands.UploadAppIntegrationIcon;` too — already added in Task 6; confirm it's present.

- [ ] **Step 2: Run the tests to verify they fail**

Run: `dotnet test Core.Test --filter "FullyQualifiedName~DeleteIcon"`
Expected: FAIL — `DeleteAppIntegrationIconCommand` does not exist, compile error.

- [ ] **Step 3: Create the command and handler**

`Core.Application/Features/Integrations/Commands/DeleteAppIntegrationIcon/DeleteAppIntegrationIconCommand.cs`:

```csharp
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Integrations.Commands.DeleteAppIntegrationIcon;

public sealed record DeleteAppIntegrationIconCommand(Guid Id) : ICommand;
```

`Core.Application/Features/Integrations/Commands/DeleteAppIntegrationIcon/DeleteAppIntegrationIconCommandHandler.cs`:

```csharp
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Integrations.Commands.DeleteAppIntegrationIcon;

public sealed class DeleteAppIntegrationIconCommandHandler(
    ICallerContextService callerContextService,
    IAppIntegrationRepository appIntegrationRepository,
    IFileStorageService fileStorageService,
    ILogger<DeleteAppIntegrationIconCommandHandler> logger) : IRequestHandler<DeleteAppIntegrationIconCommand, Result>
{
    public async Task<Result> Handle(DeleteAppIntegrationIconCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);

        if (callerResult.Value!.RoleLevel != 0)
            return Result.Failure(Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can manage app integrations."));

        var integration = await appIntegrationRepository.GetByIdAsync(request.Id, cancellationToken);
        if (integration is null)
            return Result.Failure(Error.NotFound("AppIntegration.NotFound", "Integration not found."));

        if (integration.Img is null)
            return Result.Success();

        await fileStorageService.DeleteAsync(integration.Img, cancellationToken);
        integration.Img = null;
        await appIntegrationRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Integration icon deleted — Id={Id}", request.Id);

        return Result.Success();
    }
}
```

- [ ] **Step 4: Add the DELETE endpoint to the controller**

Add this `using` to `Core.Api/Controllers/IntegrationsController.cs`:

```csharp
using Core.Application.Features.Integrations.Commands.DeleteAppIntegrationIcon;
```

Add this action inside the class:

```csharp
    [HttpDelete("{id:guid}/icon")]
    public async Task<IActionResult> DeleteIcon(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteAppIntegrationIconCommand(id), cancellationToken);
        return this.ToActionResult(result);
    }
```

- [ ] **Step 5: Run the tests to verify they pass**

Run: `dotnet test Core.Test --filter "FullyQualifiedName~DeleteIcon"`
Expected: PASS

- [ ] **Step 6: Commit**

```bash
git add -A
git commit -m "feat: add DeleteAppIntegrationIconCommand — completes the IntegrationsController surface

Co-Authored-By: Claude Sonnet 5 <noreply@anthropic.com>"
```

---

### Task 8: `IAppIntegrationSettingsProvider` — runtime secret consumption

**Files:**
- Create: `Core.Application/Common/Interfaces/IAppIntegrationSettingsProvider.cs`
- Create: `Core.Infrastructure/Services/AppIntegrationSettingsProvider.cs`
- Modify: `Core.Infrastructure/DependencyInjection.cs`
- Test: `Core.Test/AppIntegrationsTests.cs` (append)

**Interfaces:**
- Consumes: `IAppIntegrationRepository.GetByCodeAsync` (Task 2), `IAppIntegrationSecretProtector.Decrypt` (Task 3).
- Produces: `IAppIntegrationSettingsProvider.GetAsync(string code) : Task<AppIntegrationCredential?>`, `AppIntegrationCredential(string Secret, bool IsEnabled)`. This is what a future `CloudflareFileStorageService` (or similar) would inject and call — no other task in this plan consumes it, it is the plan's terminal deliverable for runtime use.

- [ ] **Step 1: Write the failing tests**

Add this `using` to `Core.Test/AppIntegrationsTests.cs`:

```csharp
using Core.Application.Common.Interfaces;
```

Append these `[Fact]`s inside the class body:

```csharp
    [Fact]
    public async Task SettingsProvider_returns_null_when_no_integration_has_that_code()
    {
        await using var ctx = AsAnon();
        var provider = ctx.Get<IAppIntegrationSettingsProvider>();

        var credential = await provider.GetAsync($"missing-{Uid()}");

        Assert.Null(credential);
    }

    [Fact]
    public async Task SettingsProvider_returns_null_when_the_integration_is_disabled()
    {
        var code = $"disabled-{Uid()}";
        await SeedIntegrationAsync(code: code, isEnabled: false);

        await using var ctx = AsAnon();
        var provider = ctx.Get<IAppIntegrationSettingsProvider>();
        var credential = await provider.GetAsync(code);

        Assert.Null(credential);
    }

    [Fact]
    public async Task SettingsProvider_decrypts_and_returns_the_secret_for_an_enabled_integration()
    {
        var code = $"enabled-{Uid()}";

        await using var setupCtx = AsAnon();
        var protector = setupCtx.Get<IAppIntegrationSecretProtector>();
        await SeedIntegrationAsync(code: code, isEnabled: true, secretEncrypted: protector.Encrypt("cf-real-token-abcd"));

        await using var ctx = AsAnon();
        var provider = ctx.Get<IAppIntegrationSettingsProvider>();
        var credential = await provider.GetAsync(code);

        Assert.NotNull(credential);
        Assert.Equal("cf-real-token-abcd", credential!.Secret);
        Assert.True(credential.IsEnabled);
    }
```

- [ ] **Step 2: Run the tests to verify they fail**

Run: `dotnet test Core.Test --filter "FullyQualifiedName~SettingsProvider"`
Expected: FAIL — `IAppIntegrationSettingsProvider` does not exist, compile error.

- [ ] **Step 3: Create the interface**

`Core.Application/Common/Interfaces/IAppIntegrationSettingsProvider.cs`:

```csharp
namespace Core.Application.Common.Interfaces;

/// <summary>
/// Runtime lookup for a feature that needs an app-wide provider's credential — e.g. a future
/// Cloudflare-backed <c>IFileStorageService</c> calling <c>GetAsync("cloudflare")</c>. Returns
/// <c>null</c> whenever the integration doesn't exist, is disabled, or has no secret set, so
/// callers never need to distinguish those cases.
/// </summary>
public interface IAppIntegrationSettingsProvider
{
    Task<AppIntegrationCredential?> GetAsync(string code, CancellationToken cancellationToken = default);
}

public sealed record AppIntegrationCredential(string Secret, bool IsEnabled);
```

- [ ] **Step 4: Create the implementation**

`Core.Infrastructure/Services/AppIntegrationSettingsProvider.cs`:

```csharp
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Infrastructure.Services;

public sealed class AppIntegrationSettingsProvider(
    IAppIntegrationRepository appIntegrationRepository,
    IAppIntegrationSecretProtector secretProtector) : IAppIntegrationSettingsProvider
{
    public async Task<AppIntegrationCredential?> GetAsync(string code, CancellationToken cancellationToken = default)
    {
        var integration = await appIntegrationRepository.GetByCodeAsync(code, cancellationToken);
        if (integration is null || !integration.IsEnabled || string.IsNullOrEmpty(integration.SecretEncrypted))
            return null;

        return new AppIntegrationCredential(secretProtector.Decrypt(integration.SecretEncrypted), integration.IsEnabled);
    }
}
```

- [ ] **Step 5: Register it in `DependencyInjection.cs`**

Add this line next to `services.AddScoped<IAppIntegrationRepository, AppIntegrationRepository>();`:

```csharp
        services.AddScoped<IAppIntegrationSettingsProvider, AppIntegrationSettingsProvider>();
```

- [ ] **Step 6: Run the tests to verify they pass**

Run: `dotnet test Core.Test --filter "FullyQualifiedName~SettingsProvider"`
Expected: PASS

- [ ] **Step 7: Run the full test suite one final time**

Run: `dotnet test`
Expected: all tests pass, including every `AppIntegrationsTests` fact from Tasks 3–8.

- [ ] **Step 8: Commit**

```bash
git add -A
git commit -m "feat: add IAppIntegrationSettingsProvider for runtime credential lookup by Code

Co-Authored-By: Claude Sonnet 5 <noreply@anthropic.com>"
```

---

### Task 9: Sync API collections (Bruno + Postman)

**Files:**
- Modify: `bruno/` (new/removed `.bru` files for the `integrations` group)
- Modify: `postman/collection.json`

**Interfaces:**
- Consumes: the finished `IntegrationsController` (GET, PUT, POST icon, DELETE icon) from Tasks 4–7, and confirms the Task 1 removals (`get-integrations.bru`/`toggle-integration.bru` already deleted) are reflected.

- [ ] **Step 1: Invoke the `api-collection-sync` skill**

Run the `api-collection-sync` skill (it reads controllers/CQRS records directly from source — no running server needed) to regenerate the Bruno and Postman collections for:
- The now-removed `/api/v1/account/integrations` GET/PUT endpoints (confirm no stale entries remain in `postman/collection.json` — the `.bru` files were already deleted in Task 1)
- The new `/api/v1/integrations` GET, PUT `{id}`, POST `{id}/icon`, DELETE `{id}/icon` endpoints

- [ ] **Step 2: Review the generated/updated files for accuracy**

Confirm the new Bruno requests use `auth: bearer` (matching every other SuperAdmin/authenticated endpoint) and the icon-upload request uses `body: multipartForm` with a `file: @file()` field, mirroring `bruno/users/upload-own-avatar.bru`.

- [ ] **Step 3: Commit**

```bash
git add -A
git commit -m "chore(collections): sync bruno/postman collections with app integrations feature

Co-Authored-By: Claude Sonnet 5 <noreply@anthropic.com>"
```

---

### Task 10: Sync documentation

**Files:**
- Modify: `CLAUDE.md`
- Modify: `README.md`
- Modify: `Plan.md`

**Interfaces:**
- Consumes: the complete, tested feature from Tasks 1–8 as the source of truth for what to document.

- [ ] **Step 1: Invoke the `docs-sync` skill**

Run the `docs-sync` skill to update:
- `CLAUDE.md`'s **API Endpoints** table — remove the two `/account/integrations` rows, add the four new `Integrations` rows (`GET /api/v1/integrations`, `PUT /api/v1/integrations/{id}`, `POST /api/v1/integrations/{id}/icon`, `DELETE /api/v1/integrations/{id}/icon}`, all "authenticated (SuperAdmin, in-handler)")
- `CLAUDE.md`'s **Domain Model** section — remove the `Integration`/`UserIntegration` entries under `User`/standalone, add an `AppIntegration` entry (app-wide, not under `User`) documenting `Code, Name, Description, Img, Category, SecretEncrypted, IsEnabled`
- `CLAUDE.md`'s **DI Composition** section — remove any mention of the old integration repository, add `IAppIntegrationRepository`, `IAppIntegrationSecretProtector`, `IAppIntegrationSettingsProvider`
- `README.md` — same endpoint-table corrections if it duplicates them
- `Plan.md` — add a dated removal/replacement note for Phase 8.8's `Integration`/`UserIntegration` feature, following the exact style of the existing 2026-08-09 Customer/CRM removal note

- [ ] **Step 2: Review the diff for accuracy**

Confirm no leftover references to `/account/integrations`, `GetMyIntegrationsQuery`, or `ToggleIntegrationCommand` remain anywhere in the three files.

- [ ] **Step 3: Commit**

```bash
git add -A
git commit -m "docs: document AppIntegration feature, remove references to the old per-user toggle

Co-Authored-By: Claude Sonnet 5 <noreply@anthropic.com>"
```
