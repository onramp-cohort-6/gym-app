# App Integrations — Design Spec

**Date:** 2026-08-12
**Status:** Approved, pending implementation plan

## Context

The starter currently has a per-user "connected apps" toggle feature: an `Integration` catalog
(`Name`, `Desc`, `Img`, `Type`) seeded with GitHub/Slack/Google/Jira/Trello/Notion, and a
`UserIntegration` join table storing a boolean `Active` per user per integration
(`GET/PUT /api/v1/account/integrations...`). It was built in Phase 8.8 alongside the
since-removed Customer/CRM module. It stores no credentials and nothing downstream consumes the
toggle — it's cosmetic scaffolding, not a working integration.

The actual need: an **app-wide, admin-managed integration registry** for real third-party
providers the app itself depends on operationally — e.g. Cloudflare for image storage. Each
provider is wired into the codebase by a developer when the feature is built (a migration seeds
a stable row with an immutable `Code`), and a SuperAdmin can subsequently edit its display fields
and credential through the API without a redeploy.

These are unrelated concerns that happen to share the word "integration." This spec removes the
per-user feature entirely and replaces it with the app-wide one.

## Goals

- Remove `Integration`/`UserIntegration` and everything referencing them.
- Add an `AppIntegration` entity: one row per third-party provider the app itself uses, with an
  immutable identity (`Code`) that application code keys off of, and editable operational fields
  (display metadata + a credential) that a SuperAdmin can change at runtime.
- New rows are only ever added via migration/seed (shipped alongside the feature that needs the
  provider, e.g. a future Cloudflare file-storage backend) — never via the API.
- SuperAdmin can edit the mutable fields, upload/replace the icon, and enable/disable a provider —
  but never create or delete a row, and never change or read back its plaintext secret.

## Non-goals

- No generic "let anyone register any integration" UI/flow — providers are added by developers,
  not admins.
- No OAuth / external-identity linking (that's the separate, already-noted `ExternalLogin` need
  for social login in Phase 8.9/10 — different entity, different purpose).
- No multi-credential key-value config in this pass (e.g. Cloudflare account ID + zone ID
  alongside the token) — YAGNI; a single `SecretEncrypted` string covers the described use case.
  If a future provider needs more than one credential, extend then.

## Removal: per-user `Integration`/`UserIntegration`

Delete entirely:
- `Core.Domain/Identity/Integration.cs`, `Core.Domain/Identity/UserIntegration.cs`
- `Core.Infrastructure/Persistence/Configurations/IntegrationConfiguration.cs`,
  `UserIntegrationConfiguration.cs`
- `Core.Infrastructure/Persistence/Repositories/IntegrationRepository.cs`,
  `Core.Application/Common/Interfaces/Repositories/IIntegrationRepository.cs`
- `DbSet<Integration>`/`DbSet<UserIntegration>` on `CoreDbContext`, and the `HasData` seed block
  (GitHub/Slack/Google/Jira/Trello/Notion, ids `...1001`–`...1006`)
- DI registration of `IIntegrationRepository` in `Core.Infrastructure/DependencyInjection.cs`
- `Core.Application/Features/Account/Queries/GetMyIntegrations/*`
- `Core.Application/Features/Account/Commands/ToggleIntegration/*`
- The two endpoints on `AccountController` (`GET/PUT /api/v1/account/integrations...`) and their
  `using` directives
- `Core.Test/AccountIntegrationsTests.cs`
- `bruno/account/get-integrations.bru`, `bruno/account/toggle-integration.bru`, and the matching
  Postman collection entries
- A new EF migration (e.g. `RemoveUserIntegrations`) dropping the `Integrations` and
  `UserIntegrations` tables — same precedent as `RemoveCustomersRenameIsTotpMfaEnabled`
- Any references in `CLAUDE.md`/`README.md`/`Plan.md` documenting the old endpoints

## New entity: `AppIntegration`

New table `AppIntegrations` (deliberately a new name — no ambiguity with the removed tables):

```csharp
public sealed class AppIntegration : AuditableEntity
{
    public string Code { get; set; } = null!;            // immutable; unique; set only by seed/migration
    public string Name { get; set; } = null!;             // editable
    public string Description { get; set; } = null!;      // editable
    public string? Img { get; set; }                      // editable only via the icon-upload endpoint
    public string Category { get; set; } = null!;         // editable, free text (e.g. "ImageStorage")
    public string? SecretEncrypted { get; set; }          // editable; encrypted at rest
    public bool IsEnabled { get; set; }                   // editable
}
```

- `Code` has a unique index. No command/DTO in the write path ever accepts `Code` — it can only
  be set by `HasData` in a migration.
- `SecretEncrypted` is encrypted via a new `IAppIntegrationSecretProtector` /
  `AppIntegrationSecretProtector`, mirroring `ITotpSecretProtector`/`TotpSecretProtector`:
  `IDataProtectionProvider.CreateProtector("Core.Infrastructure.Identity.AppIntegrationSecret.v1")`.
  The purpose string is a key-derivation input — never change it once secrets exist under it.
- No join table — this is a single app-wide row per provider, not per-user.

### EF configuration

`AppIntegrationConfiguration : IEntityTypeConfiguration<AppIntegration>` — `ToTable("AppIntegrations")`,
`HasKey(x => x.Id)`, `ValueGeneratedNever()` on `Id` (stable-GUID convention used everywhere else
in this codebase), `HasIndex(x => x.Code).IsUnique()`.

## Authorization

SuperAdmin-only, checked **inside each handler** (`caller.RoleLevel != 0` →
`Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can manage app integrations.")`) — same
pattern as `UpdateAppSettingsCommandHandler`, not a `PermissionCatalog` policy. Rationale: this
table holds live third-party credentials for the whole app; it should never be delegatable to a
regular tenant Admin the way `notifications.manage`/`tickets.manage` are.

## Endpoints — new `IntegrationsController` @ `/api/v1/integrations`

| Method | Route | Command/Query | Notes |
|---|---|---|---|
| GET | `/api/v1/integrations` | `GetAppIntegrationsQuery` | Returns `Id, Code, Name, Description, Img, Category, IsEnabled, SecretMasked` for every row. `SecretMasked` is `null` if no secret is set, else e.g. `"••••6f2a"` (last 4 chars of the *decrypted* value) — full plaintext is never serialized. |
| PUT | `/api/v1/integrations/{id}` | `UpdateAppIntegrationCommand` | Updates `Name, Description, Category, IsEnabled`. `Secret` is an optional field: non-null replaces `SecretEncrypted` (re-encrypted); omitted/null leaves the stored secret untouched. `Code` is not a property on this command. |
| POST | `/api/v1/integrations/{id}/icon` | `UploadAppIntegrationIconCommand` | `multipart/form-data`, `IFormFile` — reuses `IFileStorageService`/`ImageProcessor` (same pipeline as `UploadAvatarCommand`), sets `Img` to the resulting URL. |
| DELETE | `/api/v1/integrations/{id}/icon` | `DeleteAppIntegrationIconCommand` | Clears `Img`, mirrors `DeleteAvatarCommand`. |

No POST (create-row) and no DELETE (remove-row) endpoint on `/api/v1/integrations` itself — both
are migration/seed-only, symmetric with how a provider is introduced when its feature is built.

All four endpoints: `[Authorize]` at the controller level (any authenticated caller can hit the
action), with the SuperAdmin check enforced per-handler as described above — same shape as
`SettingsController`.

## Consuming a secret at runtime

A small application-layer service, `IAppIntegrationSettingsProvider`:

```csharp
public interface IAppIntegrationSettingsProvider
{
    Task<AppIntegrationCredential?> GetAsync(string code, CancellationToken ct = default);
}

public sealed record AppIntegrationCredential(string Secret, bool IsEnabled);
```

Looks up the row by its immutable `Code`, decrypts `SecretEncrypted` via
`IAppIntegrationSecretProtector`, and returns `null` if the row doesn't exist, has no secret, or
`IsEnabled` is false. A future `CloudflareFileStorageService` calls
`GetAsync("cloudflare")` to get its token at call time — same spirit as the existing
`FileStorage:Provider` switch in `DependencyInjection.cs`, except resolved from the DB per-call
instead of `appsettings.json` at startup, so an admin can rotate a token or flip a provider off
without a redeploy.

## Seed example (illustrative — not part of this change)

When Cloudflare support actually ships, its migration would add:

```csharp
modelBuilder.Entity<AppIntegration>().HasData(
    new AppIntegration
    {
        Id = <stable guid>,
        Code = "cloudflare",
        Name = "Cloudflare",
        Description = "Image storage & delivery via Cloudflare Images",
        Category = "ImageStorage",
        IsEnabled = false,
        SecretEncrypted = null
    });
```

Ships disabled with no secret; a SuperAdmin edits the icon/description later if desired, pastes
in the token via `PUT`, then flips `IsEnabled`.

This spec's own migration does **not** seed any real provider rows — it only creates the empty
`AppIntegrations` table and supporting infrastructure. The first real row (Cloudflare or
otherwise) ships with its own feature, per the "added when the feature is added" principle.

## Testing

New `Core.Test/AppIntegrationsTests.cs` (Testcontainers, following the `AppSettingsTests.cs`
conventions):
- SuperAdmin can list integrations; a freshly-migrated table with no seeded rows returns an empty
  list (there's nothing to seed until a real provider ships — see above).
- SuperAdmin can update `Name/Description/Category/IsEnabled` and set a new `Secret`; a
  subsequent `GET` reflects the changes and shows a masked (not plaintext) secret.
- Omitting `Secret` on an update leaves the previously-stored encrypted value unchanged
  (round-trips correctly through encrypt/decrypt).
- A non-SuperAdmin caller (regular Admin or User) gets `Forbidden` on the `PUT`/icon endpoints.
- Icon upload/delete round-trip against the existing `IFileStorageService` test doubles, same
  pattern as avatar tests.
- No test attempts to change `Code` — there's no field on the command to do so; this is enforced
  by the command shape, not by handler validation.

## Documentation

Update `CLAUDE.md` (API Endpoints table, Domain Model section, DI Composition section) and
`README.md` to remove the old `/account/integrations` rows and document the new
`/api/v1/integrations` endpoints, per the `docs-sync` skill.
