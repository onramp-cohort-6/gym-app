# Database model (ER diagram)

Generated from the EF configurations in `Core.Infrastructure/Persistence/Configurations` and the model snapshot.
FKs shown as relations; columns marked "no FK" are intentional soft references (users are soft-deleted, or the
scope is polymorphic). Re-check this file whenever a migration adds or removes an entity or relation.

```mermaid
erDiagram
  Users {
    uuid Id PK
    citext Email "nullable, unique where not deleted"
    varchar100 UsernameNormalized "unique where not deleted"
    bool IsActive
    bool IsDeleted
    bool IsPlatformAdmin
    bool IsAssistant
    bool HasLocalPassword "false = created by Google sign-in"
    int FailedLoginCount "lockout counter"
    tstz LockedUntil "lockout"
    uuid LastWorkspaceId FK "SetNull"
  }
  MfaSettings { uuid UserId PK,FK }
  NotificationSettings { uuid UserId PK,FK }
  Addresses { uuid UserId FK }
  SocialLinks { uuid UserId FK }
  PhoneNumbers { uuid UserId FK }
  Workspaces { uuid Id PK
    varchar200 Name
    int Kind "Personal or Managed"
    bool IsActive "user-deactivation cascade"
    bool IsSuspended "direct platform-admin suspension"
    timestamptz SuspendedAt
    uuid SuspendedBy
    varchar500 SuspensionReason
    varchar200 DisplayName "branding, nullable"
    varchar500 LogoUrl "nullable"
    varchar100 TimeZone "IANA id, nullable"
    varchar3 Currency "ISO 4217, nullable" }
  WorkspaceMemberships { uuid Id PK
    uuid UserId FK "cascade"
    uuid WorkspaceId FK "cascade"
    uuid RoleId FK "restrict" }
  Roles { uuid Id PK
    varchar100 Name "unique with WorkspaceId"
    int Level
    uuid WorkspaceId FK "nullable, cascade" }
  Permissions { uuid Id PK
    varchar150 Name "unique" }
  RolePermissions { uuid RoleId PK,FK
    uuid PermissionId PK,FK }
  AssistantGrants { uuid UserId FK
    uuid WorkspaceId FK
    uuid RoleId FK }
  WorkspaceInvites { uuid WorkspaceId FK "cascade"
    uuid RoleId FK "restrict"
    uuid InvitedByUserId "no FK" }
  NotificationOutboxMessages { uuid NotificationId FK "cascade"
    uuid UserId "no FK"
    text Recipient "E.164"
    int Status "Pending, Sent, DeadLetter; indexed with NextAttemptAt"
    tstz LockedUntil "claim lease" }
  WebhookSubscriptions { uuid WorkspaceId FK "cascade"
    text SecretEncrypted "Data Protection"
    text_array EventTypes }
  WebhookDeliveries { uuid WebhookSubscriptionId FK "cascade"
    uuid EventId
    int Status "Pending, Succeeded, DeadLetter; indexed with NextAttemptAt"
    tstz LockedUntil "claim lease" }
  WebhookDeliveryAttempts { uuid WebhookDeliveryId FK "cascade"
    int AttemptNumber "unique per delivery" }
  ApiKeys { uuid WorkspaceId FK "cascade"
    text KeyHash "unique, SHA-256"
    text Prefix "public"
    uuid CreatedByUserId "no FK" }
  RefreshTokens { uuid UserId FK "cascade"
    text TokenHash "unique"
    tstz ExpiresAt "indexed, retention"
    uuid CurrentWorkspaceId FK "SetNull" }
  ExternalLogins { uuid UserId FK "cascade"
    text Provider "google"
    text Subject "provider sub, unique with Provider" }
  RecoveryCodes { uuid UserId FK }
  EmailVerificationTokens { uuid UserId FK }
  PasswordResetCodes { uuid UserId FK }
  MfaOneTimeCodes { uuid UserId FK }
  Notifications { uuid Id PK
    uuid CreatedByUserId "no FK" }
  NotificationRecipients { uuid NotificationId FK
    uuid RecipientId "polymorphic, no FK" }
  UserNotifications { uuid NotificationId FK
    uuid UserId FK }
  Tickets { uuid Id PK
    uuid WorkspaceId FK "cascade"
    uuid CreatedByUserId "no FK"
    uuid AssigneeUserId "no FK" }
  TicketComments { uuid TicketId FK "cascade"
    uuid AuthorUserId "no FK" }
  FeatureSwitches { varchar64 Key
    int Level "Platform, Organisation, Membership"
    uuid ScopeId "polymorphic, no FK, cleaned on workspace delete"
    bool Enabled }
  AppSettings { uuid Id PK "singleton"
    tstz TokensValidAfter
    bool SetupCompleted }
  AppIntegrations { varchar100 Code "unique" }
  ChangelogReleases { varchar20 Version "unique" }
  ChangelogEntries { uuid ChangelogReleaseId FK "cascade" }
  UserActivityGroups { uuid UserId "no FK" }
  UserActivityEvents { uuid GroupId FK "cascade" }
  activity_logs { uuid UserId "no FK"
    uuid WorkspaceId "no FK"
    tstz CreatedAt "indexed" }
  DataProtectionKeys { int Id PK }

  Users ||--o| MfaSettings : has
  Users ||--o| NotificationSettings : has
  Users ||--o{ Addresses : has
  Users ||--o{ SocialLinks : has
  Users ||--o{ PhoneNumbers : has
  Users ||--o{ WorkspaceMemberships : member
  Workspaces ||--o{ WorkspaceMemberships : has
  Roles ||--o{ WorkspaceMemberships : grants
  Workspaces ||--o{ Roles : scopes
  Roles ||--o{ RolePermissions : has
  Permissions ||--o{ RolePermissions : in
  Users ||--o{ AssistantGrants : holds
  Workspaces ||--o{ AssistantGrants : in
  Roles ||--o{ AssistantGrants : as
  Workspaces ||--o{ WorkspaceInvites : has
  Workspaces ||--o{ ApiKeys : has
  Roles ||--o{ WorkspaceInvites : offers
  Workspaces ||--o{ WebhookSubscriptions : has
  WebhookSubscriptions ||--o{ WebhookDeliveries : queues
  WebhookDeliveries ||--o{ WebhookDeliveryAttempts : records
  Users ||--o{ RefreshTokens : owns
  Users ||--o{ RecoveryCodes : owns
  Users ||--o{ ExternalLogins : links
  Users ||--o{ EmailVerificationTokens : owns
  Users ||--o{ PasswordResetCodes : owns
  Users ||--o{ MfaOneTimeCodes : owns
  Notifications ||--o{ NotificationRecipients : targets
  Notifications ||--o{ UserNotifications : delivered
  Notifications ||--o{ NotificationOutboxMessages : queues
  Users ||--o{ UserNotifications : receives
  Workspaces ||--o{ Tickets : has
  Tickets ||--o{ TicketComments : has
  ChangelogReleases ||--o{ ChangelogEntries : has
  UserActivityGroups ||--o{ UserActivityEvents : has
```

## Housekeeping

`DataRetentionService` (hosted service, daily) deletes expired/old refresh tokens, expired verification and
one-time codes, and long-expired invites. `activity_logs` (default 365 days) and `Notifications`/`UserNotifications` (default 180 days) are purged in batches
(`Retention:*`, 0 = keep forever).

## Concurrency and case rules

- `Users`, `Roles`, `Workspaces` and `AppSettings` carry the Postgres `xmin` system column as an optimistic
  concurrency token (no DDL). A lost update surfaces as HTTP 409 instead of silently overwriting.
- `Users.Email` is `citext`: comparisons and the unique index are case-insensitive. The unique index is
  filtered on `IsDeleted = false`, so a soft-deleted account no longer blocks re-registration.
- Passwords: PBKDF2-SHA256, 600k iterations (version byte 0x02). Version 0x01 hashes (100k) still verify and
  are upgraded transparently on the next successful login.

## Remaining follow-ups

- Set `DataProtection:CertificatePath` (+ `CertificatePassword`) in every deployed environment so the key
  ring is encrypted at rest.
