# Database model (ER diagram)

Generated from the EF configurations in `Core.Infrastructure/Persistence/Configurations` and the model snapshot
(`CoreDbContextModelSnapshot.cs`, last checked on 2026-12-30 against the migration `AddBuddyMatching`).
FKs shown as relations; columns marked "no FK" are intentional soft references (users are soft-deleted, or the
scope is polymorphic). Re-check this file whenever a migration adds or removes an entity or relation.

The first diagram holds the starter tables. The gym tables follow, one diagram per module of
[docs/gym/er-diagrams.md](gym/er-diagrams.md), which keeps the full column lists and the reasons. In the gym
diagrams every table's `WorkspaceId` and user columns are shown on the column (with the delete rule), not drawn
as lines, so each diagram stays readable; a table drawn with no columns belongs to another module.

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
    uuid RoleId FK "restrict"
    varchar20 Status "Pending, Active, Rejected, Left, Cancelled; one Pending or Active per user and gym"
    varchar20 JoinSource "Code or Directory"
    uuid InvitedByUserId "no FK"
    uuid ReferredByUserId "no FK"
    uuid ApprovedByUserId "no FK" }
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
    uuid WorkspaceId "nullable, no FK"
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
    uuid CreatedByUserId "no FK"
    uuid WorkspaceId "nullable, no FK" }
  NotificationRecipients { uuid NotificationId FK
    uuid RecipientId "polymorphic, no FK"
    uuid WorkspaceId "nullable, no FK" }
  UserNotifications { uuid NotificationId FK
    uuid UserId FK
    uuid WorkspaceId "nullable, no FK" }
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
  PushDevices { uuid UserId FK "cascade"
    varchar512 Token "unique" }
  PhoneVerificationCodes { uuid PhoneNumberId FK "cascade"
    uuid UserId "no FK" }
  ConsumedMfaChallenges { uuid Id PK "token jti"
    tstz ExpiresAt "indexed" }
  MfaResetRequests { uuid UserId FK "cascade, one open request per user"
    varchar128 CancelTokenHash "unique" }
  IdempotencyRecords { uuid UserId "no FK"
    uuid WorkspaceId "no FK"
    varchar300 Route
    uuid Key "unique with UserId, WorkspaceId, Route"
    tstz ExpiresAt "indexed" }
  JobDefinitions { varchar100 Key "unique" }
  JobRuns { uuid JobDefinitionId FK "restrict"
    int Status }
  JobRunLogs { uuid JobRunId FK "cascade"
    bigint Sequence "unique per run" }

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
  Users ||--o{ PushDevices : owns
  PhoneNumbers ||--o{ PhoneVerificationCodes : verifies
  Users ||--o{ MfaResetRequests : requests
  JobDefinitions ||--o{ JobRuns : runs
  JobRuns ||--o{ JobRunLogs : logs
```

## Gym tables

Not built yet, so not drawn: module 2 (memberships and accounting, V2) and the module 11 coach plans. The starter
notification tables used by module 10 are in the first diagram.

### Module 1 - Gyms (gym tables)

```mermaid
erDiagram
  %% MODULE 1 - Gyms (gym tables)
  GymSettings {
    uuid WorkspaceId PK,FK "cascade"
    varchar64 CheckInQrToken "unique (CheckInQrToken)"
    varchar32 JoinCode "unique (JoinCode)"
  }
  GymPolicies {
    uuid WorkspaceId PK,FK "cascade"
  }
  MemberProfiles {
    uuid WorkspaceMembershipId PK,FK "WorkspaceMemberships, cascade"
    varchar10 InviteCode "nullable; unique (InviteCode) where InviteCode IS NOT NULL"
    uuid WorkspaceId "no FK; unique (WorkspaceId, MemberNumber) where MemberNumber IS NOT NULL"
  }
  GymOpeningHours {
    uuid Id PK
    uuid WorkspaceId FK "cascade"
  }
  GymAmenities {
    uuid WorkspaceId PK,FK "cascade"
    varchar50 Code PK "nullable"
  }
  GymBlocks {
    uuid WorkspaceId PK,FK "cascade"
    uuid UserId PK,FK "Users, cascade"
    uuid BlockedByUserId "no FK"
  }

  WorkspaceMemberships ||--o| MemberProfiles : "WorkspaceMembershipId"
```

### Module 3 - Services and booking

```mermaid
erDiagram
  %% MODULE 3 - Services and booking
  Spaces {
    uuid Id PK
    uuid WorkspaceId FK "cascade; unique (WorkspaceId, Name)"
  }
  SpaceHours {
    uuid Id PK
    uuid SpaceId FK "Spaces, cascade"
    uuid WorkspaceId FK "cascade"
  }
  Services {
    uuid Id PK
    varchar20 Kind
    uuid WorkspaceId FK "cascade"
  }
  SessionSeries {
    uuid Id PK
    uuid CoachUserId FK "Users, no action; nullable"
    uuid ServiceId FK "Services, no action"
    uuid SpaceId FK "Spaces, no action; nullable"
    uuid WorkspaceId FK "cascade"
  }
  Sessions {
    uuid Id PK
    uuid CoachUserId FK "Users, no action; nullable"
    uuid SeriesId FK "SessionSeries, no action; nullable"
    uuid ServiceId FK "Services, no action"
    uuid SpaceId FK "Spaces, no action; nullable"
    varchar20 Status
    uuid WorkspaceId FK "cascade"
  }
  Bookings {
    uuid Id PK
    uuid CheckInId FK "CheckIns, no action; nullable"
    uuid DecidedByUserId FK "Users, no action; nullable"
    uuid MemberUserId FK "Users, no action"
    uuid SessionId FK "Sessions, no action; unique (SessionId, MemberUserId) where Status IN ('Requested', 'Approved', 'CancelRequested')"
    varchar20 Source
    varchar20 Status
    uuid WorkspaceId FK "cascade"
  }
  CoachAvailability {
    uuid Id PK
    uuid CoachUserId FK "Users, no action"
    uuid WorkspaceId FK "cascade"
  }
  CoachTimeOff {
    uuid Id PK
    uuid CoachUserId FK "Users, no action"
    uuid WorkspaceId FK "cascade"
  }

  Spaces ||--o{ SpaceHours : "SpaceId"
  Services ||--o{ SessionSeries : "ServiceId"
  Spaces |o--o{ SessionSeries : "SpaceId"
  SessionSeries |o--o{ Sessions : "SeriesId"
  Services ||--o{ Sessions : "ServiceId"
  Spaces |o--o{ Sessions : "SpaceId"
  CheckIns |o--o{ Bookings : "CheckInId"
  Sessions ||--o{ Bookings : "SessionId"
```

### Module 4 - Check-in, points, badges, leaderboards

```mermaid
erDiagram
  %% MODULE 4 - Check-in, points, badges, leaderboards
  CheckIns {
    uuid Id PK
    uuid CorrectedByUserId FK "Users, no action; nullable"
    varchar20 Method
    varchar20 RefusalReason "nullable"
    varchar20 Status
    uuid UserId FK "Users, no action"
    uuid WorkspaceId FK "cascade; unique (WorkspaceId, UserId, LocalDate) where Status = 'Accepted'"
  }
  Levels {
    int LevelNumber PK
  }
  Badges {
    uuid Id PK
    varchar50 Code "unique (Code)"
  }
  PointRules {
    uuid Id PK
    uuid WorkspaceId FK "cascade; unique (WorkspaceId, Code)"
  }
  PointTransactions {
    uuid Id PK
    uuid AwardedByUserId FK "Users, no action; nullable"
    varchar200 IdempotencyKey "unique (IdempotencyKey)"
    uuid RuleId FK "PointRules, no action; nullable"
    uuid SourceId "no FK; nullable"
    uuid UserId FK "Users, no action"
    uuid WorkspaceId FK "cascade"
  }
  MemberPoints {
    uuid WorkspaceId PK,FK "cascade"
    uuid UserId PK,FK "Users, no action"
    int LevelNumber FK "Levels, no action"
  }
  UserBadges {
    uuid Id PK
    uuid BadgeId FK "Badges, no action"
    uuid UserId FK "Users, no action"
    uuid WorkspaceId FK "cascade; unique (WorkspaceId, UserId, BadgeId)"
  }
  DoublePointsWindows {
    uuid Id PK
    uuid WorkspaceId FK "cascade"
  }
  LeaderboardSnapshots {
    uuid Id PK
    uuid WorkspaceId FK "cascade; unique (WorkspaceId, Period, PeriodStart)"
  }
  LeaderboardEntries {
    uuid Id PK
    uuid SnapshotId FK "LeaderboardSnapshots, cascade; unique (SnapshotId, UserId)"
    uuid UserId FK "Users, no action"
    uuid WorkspaceId FK "cascade"
  }

  PointRules |o--o{ PointTransactions : "RuleId"
  Levels ||--o{ MemberPoints : "LevelNumber"
  Badges ||--o{ UserBadges : "BadgeId"
  LeaderboardSnapshots ||--o{ LeaderboardEntries : "SnapshotId"
```

### Module 5 - Challenges

```mermaid
erDiagram
  %% MODULE 5 - Challenges
  Challenges {
    uuid Id PK
    uuid CreatedByUserId FK "Users, no action"
    uuid MediaAssetId FK "MediaAssets, no action; nullable"
    varchar20 Metric
    varchar20 Status
    uuid WorkspaceId FK "cascade"
  }
  ChallengeRewards {
    uuid Id PK
    uuid BadgeId FK "Badges, no action; nullable"
    uuid ChallengeId FK "Challenges, cascade; unique (ChallengeId, Rank)"
    uuid WorkspaceId FK "cascade"
  }
  ChallengeParticipants {
    uuid Id PK
    uuid ChallengeId FK "Challenges, no action; unique (ChallengeId, UserId)"
    uuid RewardTransactionId FK "PointTransactions, no action; nullable; unique (RewardTransactionId) where RewardTransactionId IS NOT NULL"
    uuid UserId FK "Users, no action"
    uuid WorkspaceId FK "cascade"
  }

  MediaAssets |o--o{ Challenges : "MediaAssetId"
  Badges |o--o{ ChallengeRewards : "BadgeId"
  Challenges ||--o{ ChallengeRewards : "ChallengeId"
  Challenges ||--o{ ChallengeParticipants : "ChallengeId"
  PointTransactions |o--o{ ChallengeParticipants : "RewardTransactionId"
```

### Module 6 - Gym shop

```mermaid
erDiagram
  %% MODULE 6 - Gym shop
  ShopCategories {
    uuid Id PK
    uuid WorkspaceId FK "cascade; unique (WorkspaceId, Name)"
  }
  ShopItems {
    uuid Id PK
    uuid CategoryId FK "ShopCategories, no action"
    uuid MediaAssetId FK "MediaAssets, no action; nullable"
    uuid WorkspaceId FK "cascade"
  }
  ShopReservations {
    uuid Id PK
    uuid HandledByUserId FK "Users, no action; nullable"
    uuid ItemId FK "ShopItems, no action"
    uuid PaymentRecordId "no FK; nullable"
    uuid SpendTransactionId FK "PointTransactions, no action; nullable; unique (SpendTransactionId) where SpendTransactionId IS NOT NULL"
    varchar20 Status
    uuid UserId FK "Users, no action"
    uuid WorkspaceId FK "cascade; unique (WorkspaceId, ReservationNumber)"
  }

  ShopCategories ||--o{ ShopItems : "CategoryId"
  MediaAssets |o--o{ ShopItems : "MediaAssetId"
  ShopItems ||--o{ ShopReservations : "ItemId"
  PointTransactions |o--o{ ShopReservations : "SpendTransactionId"
```

### Module 7 - Social feed

```mermaid
erDiagram
  %% MODULE 7 - Social feed
  MediaAssets {
    uuid Id PK
    varchar20 Kind
    uuid OwnerUserId FK "Users, cascade"
    varchar20 Status
    uuid WorkspaceId FK "cascade"
  }
  Posts {
    uuid Id PK
    uuid AuthorUserId FK "Users, no action"
    uuid MediaAssetId FK "MediaAssets, no action; nullable; unique (MediaAssetId) where MediaAssetId IS NOT NULL"
    varchar20 Status
    varchar20 Type
    uuid WorkspaceId FK "cascade"
  }
  Comments {
    uuid Id PK
    uuid AuthorUserId FK "Users, no action"
    uuid MediaAssetId FK "MediaAssets, no action; nullable"
    uuid ParentCommentId FK "Comments, no action; nullable"
    uuid PostId FK "Posts, no action"
    varchar20 Status
    uuid WorkspaceId FK "cascade"
  }
  PostLikes {
    uuid PostId PK,FK "Posts, cascade"
    uuid UserId PK,FK "Users, no action"
    uuid WorkspaceId FK "cascade"
  }
  CommentLikes {
    uuid CommentId PK,FK "Comments, cascade"
    uuid UserId PK,FK "Users, no action"
    uuid WorkspaceId FK "cascade"
  }
  StoryViews {
    uuid PostId PK,FK "Posts, cascade"
    uuid ViewerUserId PK,FK "Users, no action"
    uuid WorkspaceId FK "cascade"
  }

  MediaAssets |o--o{ Posts : "MediaAssetId"
  MediaAssets |o--o{ Comments : "MediaAssetId"
  Comments |o--o{ Comments : "ParentCommentId"
  Posts ||--o{ Comments : "PostId"
  Posts ||--o{ PostLikes : "PostId"
  Comments ||--o{ CommentLikes : "CommentId"
  Posts ||--o{ StoryViews : "PostId"
```

### Module 8 - Chat and train together

```mermaid
erDiagram
  %% MODULE 8 - Chat and train together
  Conversations {
    uuid Id PK
    varchar20 Status
    varchar20 Type
    uuid WorkspaceId FK "cascade; unique (WorkspaceId) where Type = 'GymChannel'; unique (WorkspaceId, DirectKey) where DirectKey IS NOT NULL"
  }
  ConversationParticipants {
    uuid ConversationId PK,FK "Conversations, cascade"
    uuid UserId PK,FK "Users, no action"
    uuid WorkspaceId FK "cascade"
  }
  Messages {
    uuid Id PK
    uuid ConversationId FK "Conversations, no action"
    uuid ReplyToStoryId FK "Posts, no action; nullable"
    uuid SenderUserId FK "Users, no action"
    varchar20 Status
    uuid WorkspaceId FK "cascade"
  }
  TrainTogetherRequests {
    uuid Id PK
    uuid RequesterUserId FK "Users, no action"
    varchar20 Status
    uuid TargetUserId FK "Users, no action"
    uuid WorkspaceId FK "cascade; unique (WorkspaceId, RequesterUserId, TargetUserId) where Status = 'Pending'"
  }
  Partnerships {
    uuid Id PK
    uuid ConversationId FK "Conversations, no action; unique (ConversationId)"
    uuid EndedByUserId FK "Users, no action; nullable"
    uuid RequestId FK "TrainTogetherRequests, no action; unique (RequestId)"
    varchar20 Status
    uuid UserAId FK "Users, no action"
    uuid UserBId FK "Users, no action"
    uuid WorkspaceId FK "cascade; unique (WorkspaceId, UserAId, UserBId) where Status = 'Active'"
  }

  Conversations ||--o{ ConversationParticipants : "ConversationId"
  Conversations ||--o{ Messages : "ConversationId"
  Posts |o--o{ Messages : "ReplyToStoryId"
  Conversations ||--o| Partnerships : "ConversationId"
  TrainTogetherRequests ||--o| Partnerships : "RequestId"
```

### Module 9 - Reports and moderation

```mermaid
erDiagram
  %% MODULE 9 - Reports and moderation
  ReportCases {
    uuid Id PK
    uuid CommentId FK "Comments, no action; nullable; unique (CommentId) where CommentId IS NOT NULL"
    uuid MessageId FK "Messages, no action; nullable; unique (MessageId) where MessageId IS NOT NULL"
    uuid PostId FK "Posts, no action; nullable; unique (PostId) where PostId IS NOT NULL"
    uuid ReportedUserId FK "Users, no action"
    uuid ResolvedByUserId FK "Users, no action; nullable"
    varchar20 Status
    uuid WorkspaceId FK "cascade"
  }
  Reports {
    uuid Id PK
    uuid CaseId FK "ReportCases, cascade; unique (CaseId, ReporterUserId)"
    uuid ReporterUserId FK "Users, no action"
    uuid WorkspaceId FK "cascade"
  }
  ModerationActions {
    uuid Id PK
    uuid ActionByUserId FK "Users, no action"
    uuid CaseId FK "ReportCases, cascade"
    uuid WorkspaceId FK "cascade"
  }

  Comments |o--o{ ReportCases : "CommentId"
  Messages |o--o{ ReportCases : "MessageId"
  Posts |o--o{ ReportCases : "PostId"
  ReportCases ||--o{ Reports : "CaseId"
  ReportCases ||--o{ ModerationActions : "CaseId"
```

### Module 10 - Outbox and Comeback Engine

```mermaid
erDiagram
  %% MODULE 10 - Outbox and Comeback Engine
  OutboxEvents {
    uuid Id PK
    uuid AggregateId "no FK"
    varchar100 Type
    uuid WorkspaceId "no FK; nullable"
  }
  ComebackRules {
    uuid Id PK
    uuid WorkspaceId FK "cascade"
  }
  ComebackCases {
    uuid Id PK
    uuid ApprovedByUserId FK "Users, no action; nullable"
    uuid NotificationId FK "Notifications, SetNull; nullable"
    uuid ReturnCheckInId FK "CheckIns, SetNull; nullable"
    uuid RuleId FK "ComebackRules, no action"
    varchar20 Status
    uuid UserId FK "Users, no action"
    uuid WorkspaceId FK "cascade; unique (WorkspaceId, UserId) where Status IN ('PendingApproval', 'Approved', 'Sent', 'Tracking')"
  }

  Notifications |o--o{ ComebackCases : "NotificationId"
  CheckIns |o--o{ ComebackCases : "ReturnCheckInId"
  ComebackRules ||--o{ ComebackCases : "RuleId"
```

### Module 11 - AI

```mermaid
erDiagram
  %% MODULE 11 - AI
  KnowledgeDocuments {
    uuid Id PK
    uuid CreatedByUserId FK "Users, no action"
    uuid MediaAssetId FK "MediaAssets, no action; nullable"
    varchar20 Status
    uuid WorkspaceId FK "cascade"
  }
  KnowledgeChunks {
    uuid Id PK
    uuid DocumentId FK "KnowledgeDocuments, cascade; unique (DocumentId, ChunkIndex)"
    vector1024 Embedding
    uuid WorkspaceId FK "cascade"
  }
  AssistantConversations {
    uuid Id PK
    varchar20 Status
    uuid UserId FK "Users, no action"
    uuid WorkspaceId FK "cascade"
  }
  AssistantMessages {
    uuid Id PK
    uuid ConversationId FK "AssistantConversations, no action"
    varchar20 Role
    uuid WorkspaceId FK "cascade"
  }
  AssistantCitations {
    uuid Id PK
    uuid ChunkId FK "KnowledgeChunks, cascade"
    uuid MessageId FK "AssistantMessages, cascade; unique (MessageId, Rank)"
    uuid WorkspaceId FK "cascade"
  }
  EscalationRequests {
    uuid Id PK
    uuid AnswerMessageId FK "AssistantMessages, no action; nullable; unique (AnswerMessageId)"
    uuid AssignedToUserId FK "Users, no action; nullable"
    uuid ConversationId FK "AssistantConversations, no action; unique (ConversationId) where Status = 'Open'"
    uuid QuestionMessageId FK "AssistantMessages, no action; nullable"
    uuid RequestedByUserId FK "Users, no action"
    varchar20 Status
    uuid WorkspaceId FK "cascade"
  }
  AiUsageLogs {
    uuid Id PK
    uuid UserId FK "Users, no action; nullable"
    uuid WorkspaceId FK "cascade"
  }
  MemberProfileVectors {
    uuid WorkspaceId PK,FK "cascade"
    uuid UserId PK,FK "Users, no action"
    vector1024 Embedding
  }
  BuddySuggestions {
    uuid Id PK
    varchar20 Status
    uuid SuggestedUserId FK "Users, no action"
    uuid UserId FK "Users, no action"
    uuid WorkspaceId FK "cascade; unique (WorkspaceId, UserId, SuggestedUserId)"
  }

  MediaAssets |o--o{ KnowledgeDocuments : "MediaAssetId"
  KnowledgeDocuments ||--o{ KnowledgeChunks : "DocumentId"
  AssistantConversations ||--o{ AssistantMessages : "ConversationId"
  KnowledgeChunks ||--o{ AssistantCitations : "ChunkId"
  AssistantMessages ||--o{ AssistantCitations : "MessageId"
  AssistantMessages |o--o| EscalationRequests : "AnswerMessageId"
  AssistantConversations ||--o{ EscalationRequests : "ConversationId"
  AssistantMessages |o--o{ EscalationRequests : "QuestionMessageId"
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
