# ER diagrams - Gym Community Platform (OnRamp)

Date: 2026-12-30. Version 4.3 (built status checked against the migrations on 2026-12-30; memberships and accounting moved to V2, see decision 3). Version 4.2 (2026-12-19, P.5: invite codes, notification switches, comeback rule, review decisions; see "Changes in v4.2"). Version 4.1 (2026-12-07) matched the starter code: Workspace.TimeZone, Workspace.LogoUrl, PushDevices. Status: modules 1 and 3 to 11 and gym discovery are built (list below). Module 2 (memberships and accounting), the coach plan tables of module 11 and SaaS billing are not built and stay as drawn here. The as-built table list is `docs/er-diagram.md`.

## Built so far
Checked against `Core.Infrastructure/Persistence/Migrations` on `development` (2026-12-30).

- Tenancy: `IGymScoped` (`Core.Domain/Common`) and one global query filter on `WorkspaceId` (`Core.Infrastructure/Persistence/TenantQueryFilter.cs`, session workspace from `ITenantScope`; no workspace means no rows).
- Architecture test: `TenancyArchitectureTests` fails the build when a table is neither `IGymScoped` nor classified (gym explicit, user, global, other).
- Module 1, identity, gyms, roles: `GymSettings`, `GymPolicies`, `MemberProfiles` (`AddGymSettingsPoliciesMemberProfile`), the 14 gym permissions and the gym roles Manager, Coach, Front desk, Member (`AddGymPermissionsAndRoles`; `dashboard.access` and `knowledge.manage` came with later migrations), `IdempotencyRecords` (`AddIdempotencyRecords`, `AddIdempotencyLeaseId`), membership status, approval and invite codes (`AddMembershipStatusAndInviteCode`).
- Gym discovery (M1.21 to M1.23): `GymOpeningHours`, `GymAmenities`, `GymBlocks` and the listing and join source columns (`AddGymListing`, `AddGymHoursAmenities`, `AddJoinSource`, `AddGymBlocks`).
- Module 3, services and booking: `Spaces`, `SpaceHours`, `Services`, `SessionSeries`, `Sessions`, `Bookings`, `CoachAvailability`, `CoachTimeOff` (`AddBookingTables`, `AddGymBookingCancelWindow`, `AddBookingJobs`).
- Module 4, check-in, points, badges, leaderboards: `Levels`, `Badges` (`AddLevelsAndBadges`), `CheckIns`, `PointRules`, `PointTransactions`, `MemberPoints`, `UserBadges`, `DoublePointsWindows`, `LeaderboardSnapshots`, `LeaderboardEntries` (`AddCheckInsAndPoints`, `AddPointsJobs`, `AddPointsBadgeCheckJob`).
- Module 5, challenges: `Challenges`, `ChallengeRewards`, `ChallengeParticipants` (`AddChallengeTables`).
- Module 6, gym shop: `ShopCategories`, `ShopItems`, `ShopReservations` (`AddShopTables`, `AddShopReservationExpiryJob`).
- Module 7, social feed: `MediaAssets` (presigned upload to Cloudflare R2; `AddMediaAssets`, `AddMediaProcessing`), `Posts`, `Comments`, `PostLikes`, `CommentLikes`, `StoryViews` (`AddSocialTables`).
- Module 8, chat and train together: `Conversations`, `ConversationParticipants`, `Messages` (`AddChatAndModerationTables`), `TrainTogetherRequests`, `Partnerships` (`AddTrainTogether`).
- Module 9, reports and moderation: `ReportCases`, `Reports`, `ModerationActions` (`AddChatAndModerationTables`).
- Module 10, notifications, outbox, Comeback Engine: `OutboxEvents` (`AddOutboxEvents`; nullable `WorkspaceId`, no FK; the push delivery handler base class is built on it), a nullable `WorkspaceId` on the starter notification tables (`AddNotificationWorkspaceId`), the notification switches on `MemberProfiles` (`AddNotificationSwitches`), the notification entity link (`AddNotificationEntity`), `ComebackRules`, `ComebackCases` (`AddComeback`).
- Module 11, AI: `KnowledgeDocuments`, `KnowledgeChunks`, `AssistantConversations`, `AssistantMessages`, `AssistantCitations`, `EscalationRequests`, `AiUsageLogs` (`AddAiKnowledgeAssistantTables`, `SizeKnowledgeEmbeddings`), `MemberProfileVectors`, `BuddySuggestions` (`AddBuddyMatching`).
- `PushDevices` (starter table, `AddPushDevices`).
- Not built:
  - Module 2, memberships and accounting (`MembershipPlans`, `MemberSubscriptions`, `Dues`, `PaymentRecords`): V2, see decision 3, #432 and #433. `TurnAccountingOffByDefault` switches `gym.accounting` off.
  - Module 11 coach plans (`CoachPlans`, `CoachPlanItems`): see #232 and #233.
  - SaaS billing: V2, see "SaaS billing" below and #665.

## How to use
- Open https://mermaid.live , paste ONE diagram block (without the ``` lines).
- Every diagram was rendered with the Mermaid CLI without errors.
- Start with the overall map, then the tenancy rule, then module by module.

## Tenancy rule (most important)
- One gym = one workspace. Every gym-owned table has its own `WorkspaceId`, **including child tables** (likes, participants, reports, citations ...). Each module diagram draws a `Workspaces ||--o{` line to every gym table.
- Why on child tables too: one EF Core global query filter on `WorkspaceId` then protects everything, and a missed join cannot leak another gym's data.
- Child rows must have the same `WorkspaceId` as their parent (composite foreign key or a check in the handler).
- Built: `TenancyArchitectureTests` fails the build if a table is neither `IGymScoped` nor classified with a reason (a new table also needs a row in the matrix below).
- Built: a nullable `WorkspaceId` on the starter notification tables (a small starter change, see decision 8).

## Tenancy matrix
| Module | Table | Tenancy |
|---|---|---|
| 1 | AssistantGrants | Gym scoped (has WorkspaceId) |
| 1 | FeatureSwitches | Polymorphic (ScopeId = platform, gym or membership) |
| 1 | GymAmenities | Gym scoped (has WorkspaceId) |
| 1 | GymBlocks | Gym scoped (has WorkspaceId) |
| 1 | GymOpeningHours | Gym scoped (has WorkspaceId) |
| 1 | GymPolicies | Gym scoped (has WorkspaceId) |
| 1 | GymSettings | Gym scoped (has WorkspaceId) |
| 1 | IdempotencyRecords | Gym explicit: UserId + WorkspaceId from the token, not auto-filtered |
| 1 | MemberProfiles | Gym scoped (has WorkspaceId) |
| 1 | Permissions | Global (platform owned) |
| 1 | RefreshTokens | User scoped |
| 1 | RolePermissions | Through Roles (Roles has WorkspaceId, null = global) |
| 1 | Roles | Gym scoped (has WorkspaceId) |
| 1 | PushDevices | User scoped |
| 1 | Users | User scoped |
| 1 | WorkspaceInvites | Gym scoped (has WorkspaceId) |
| 1 | WorkspaceMemberships | Gym scoped (has WorkspaceId) |
| 1 | Workspaces | Tenant root |
| 2 | Dues | Gym scoped (has WorkspaceId) |
| 2 | MemberSubscriptions | Gym scoped (has WorkspaceId) |
| 2 | MembershipPlans | Gym scoped (has WorkspaceId) |
| 2 | PaymentRecords | Gym scoped (has WorkspaceId) |
| 3 | Bookings | Gym scoped (has WorkspaceId) |
| 3 | CoachAvailability | Gym scoped (has WorkspaceId) |
| 3 | CoachTimeOff | Gym scoped (has WorkspaceId) |
| 3 | Services | Gym scoped (has WorkspaceId) |
| 3 | SessionSeries | Gym scoped (has WorkspaceId) |
| 3 | Sessions | Gym scoped (has WorkspaceId) |
| 3 | SpaceHours | Gym scoped (has WorkspaceId) |
| 3 | Spaces | Gym scoped (has WorkspaceId) |
| 4 | Badges | Global (platform owned) |
| 4 | CheckIns | Gym scoped (has WorkspaceId) |
| 4 | DoublePointsWindows | Gym scoped (has WorkspaceId) |
| 4 | LeaderboardEntries | Gym scoped (has WorkspaceId) |
| 4 | LeaderboardSnapshots | Gym scoped (has WorkspaceId) |
| 4 | Levels | Global (platform owned) |
| 4 | MemberPoints | Gym scoped (has WorkspaceId) |
| 4 | PointRules | Gym scoped (has WorkspaceId) |
| 4 | PointTransactions | Gym scoped (has WorkspaceId) |
| 4 | UserBadges | Gym scoped (has WorkspaceId) |
| 5 | ChallengeParticipants | Gym scoped (has WorkspaceId) |
| 5 | ChallengeRewards | Gym scoped (has WorkspaceId) |
| 5 | Challenges | Gym scoped (has WorkspaceId) |
| 6 | ShopCategories | Gym scoped (has WorkspaceId) |
| 6 | ShopItems | Gym scoped (has WorkspaceId) |
| 6 | ShopReservations | Gym scoped (has WorkspaceId) |
| 7 | CommentLikes | Gym scoped (has WorkspaceId) |
| 7 | Comments | Gym scoped (has WorkspaceId) |
| 7 | MediaAssets | Gym scoped (has WorkspaceId) |
| 7 | PostLikes | Gym scoped (has WorkspaceId) |
| 7 | Posts | Gym scoped (has WorkspaceId) |
| 7 | StoryViews | Gym scoped (has WorkspaceId) |
| 8 | ConversationParticipants | Gym scoped (has WorkspaceId) |
| 8 | Conversations | Gym scoped (has WorkspaceId) |
| 8 | Messages | Gym scoped (has WorkspaceId) |
| 8 | Partnerships | Gym scoped (has WorkspaceId) |
| 8 | TrainTogetherRequests | Gym scoped (has WorkspaceId) |
| 9 | ModerationActions | Gym scoped (has WorkspaceId) |
| 9 | ReportCases | Gym scoped (has WorkspaceId) |
| 9 | Reports | Gym scoped (has WorkspaceId) |
| 10 | ComebackCases | Gym scoped (has WorkspaceId) |
| 10 | ComebackRules | Gym scoped (has WorkspaceId) |
| 10 | NotificationRecipients | Gym scoped (has WorkspaceId) |
| 10 | Notifications | Gym scoped (has WorkspaceId) |
| 10 | OutboxEvents | Gym scoped (WorkspaceId nullable, no FK) |
| 10 | UserNotifications | Gym scoped (has WorkspaceId) |
| 11 | AiUsageLogs | Gym scoped (has WorkspaceId) |
| 11 | AssistantCitations | Gym scoped (has WorkspaceId) |
| 11 | AssistantConversations | Gym scoped (has WorkspaceId) |
| 11 | AssistantMessages | Gym scoped (has WorkspaceId) |
| 11 | BuddySuggestions | Gym scoped (has WorkspaceId) |
| 11 | CoachPlanItems | Gym scoped (has WorkspaceId) |
| 11 | CoachPlans | Gym scoped (has WorkspaceId) |
| 11 | EscalationRequests | Gym scoped (has WorkspaceId) |
| 11 | KnowledgeChunks | Gym scoped (has WorkspaceId) |
| 11 | KnowledgeDocuments | Gym scoped (has WorkspaceId) |
| 11 | MemberProfileVectors | Gym scoped (has WorkspaceId) |

## Legend
- PK = primary key, FK = foreign key, UK = unique. Quoted text after a column is a note.
- Audit columns (CreatedAt, CreatedBy, UpdatedAt, UpdatedBy) come from the starter and are not repeated. All times UTC (`tstz`). Ids are `uuid`.
- A box with only `uuid Id PK` and `module N` is a stub: the real table is in module N.
- NEW = not in the starter. No followers anywhere.

## Overall map
All tables and links, colour = module. The Users and Workspaces hub links are hidden here (every gym table links to Workspaces, see the matrix and each module).

```mermaid
erDiagram
  direction LR
  %% OVERALL MAP - every table, every link. Colour = module. Columns are in the module diagrams.
  %% Users and Workspaces are the two hubs: almost every table carries WorkspaceId and many carry a UserId. Those links are hidden here (they are in each module diagram).
  %% Starter-only tables (MFA, codes, tickets, changelog, activity logs) are in docs/er-diagram.md of the repo.


  %% --- Module 1: Identity, gyms, roles ---
  Users ||--o{ WorkspaceMemberships : "joins gyms"
  Workspaces ||--o{ WorkspaceMemberships : "has members"
  Roles ||--o{ WorkspaceMemberships : "granted as"
  Roles ||--o{ RolePermissions : has
  Permissions ||--o{ RolePermissions : "granted in"
  WorkspaceMemberships ||--|| MemberProfiles : "described by"
  Roles ||--o{ WorkspaceInvites : offers
  Roles ||--o{ AssistantGrants : as

  %% --- Module 2: Memberships and accounting ---
  MembershipPlans ||--o{ MemberSubscriptions : "bought as"
  MemberSubscriptions |o--o| MemberSubscriptions : "renewed from"
  MemberSubscriptions ||--o{ Dues : "creates"
  PaymentRecords |o--o{ Dues : "settles"
  MemberSubscriptions |o--o{ PaymentRecords : "paid with"
  PaymentRecords |o--o| ShopReservations : "counter payment of"
  Bookings |o--o{ PaymentRecords : "service paid by"

  %% --- Module 3: Services and booking ---
  Spaces ||--o{ SpaceHours : "open during"
  Services ||--o{ SessionSeries : "repeats as"
  Spaces |o--o{ SessionSeries : hosts
  Services ||--o{ Sessions : "scheduled as"
  Spaces |o--o{ Sessions : hosts
  SessionSeries |o--o{ Sessions : generates
  Sessions ||--o{ Bookings : "requested for"
  CheckIns |o--o{ Bookings : "proves attendance"
  CoachPlanItems |o--o| Bookings : "creates request"

  %% --- Module 4: Check-in, points, badges ---
  PointRules |o--o{ PointTransactions : "earned by"
  Levels ||--o{ MemberPoints : "reached"
  Badges ||--o{ UserBadges : "awarded as"
  LeaderboardSnapshots ||--o{ LeaderboardEntries : ranks
  Challenges |o--o{ PointTransactions : "bonus from"

  %% --- Module 5: Challenges ---
  Challenges ||--o{ ChallengeRewards : "pays"
  Badges |o--o{ ChallengeRewards : "awards"
  Challenges ||--o{ ChallengeParticipants : "joined by"
  PointTransactions |o--o| ChallengeParticipants : "bonus paid as"

  %% --- Module 6: Gym shop ---
  ShopCategories ||--o{ ShopItems : groups
  MediaAssets |o--o{ ShopItems : "item photo"
  ShopItems ||--o{ ShopReservations : "reserved as"
  PointTransactions |o--o| ShopReservations : "points taken by"

  %% --- Module 7: Social feed ---
  MediaAssets |o--o| Posts : "one media"
  Posts ||--o{ Comments : "has, not stories"
  Comments |o--o{ Comments : "replies, one level"
  MediaAssets |o--o| Comments : "V2 image"
  Posts ||--o{ PostLikes : "liked by"
  Comments ||--o{ CommentLikes : "liked by"
  Posts ||--o{ StoryViews : "seen in"

  %% --- Module 8: Chat and train together ---
  Conversations ||--o{ ConversationParticipants : has
  Conversations ||--o{ Messages : holds
  Posts |o--o{ Messages : "story reply to"
  TrainTogetherRequests ||--o| Partnerships : "accepted into"
  Partnerships ||--|| Conversations : "has chat"

  %% --- Module 9: Reports and moderation ---
  Posts |o--o{ ReportCases : "or"
  Comments |o--o{ ReportCases : "or"
  Messages |o--o{ ReportCases : "or"
  ReportCases ||--o{ Reports : "filed as"
  ReportCases ||--o{ ModerationActions : "decided by"

  %% --- Module 10: Notifications, outbox, Comeback Engine ---
  Notifications ||--o{ NotificationRecipients : targets
  Notifications ||--o{ UserNotifications : "delivered as"
  ComebackRules ||--o{ ComebackCases : detects
  Notifications |o--o| ComebackCases : "outreach message"
  CheckIns |o--o| ComebackCases : "return proof"

  %% --- Module 11: AI ---
  MediaAssets |o--o{ KnowledgeDocuments : "uploaded file"
  KnowledgeDocuments ||--o{ KnowledgeChunks : "split into"
  AssistantConversations ||--o{ AssistantMessages : holds
  AssistantMessages ||--o{ AssistantCitations : cites
  KnowledgeChunks ||--o{ AssistantCitations : "cited as"
  AssistantConversations ||--o{ EscalationRequests : "escalated as"
  AssistantMessages |o--o| EscalationRequests : "staff answer"
  CoachPlans ||--o{ CoachPlanItems : "made of"
  Services |o--o{ CoachPlanItems : uses
  Sessions |o--o{ CoachPlanItems : uses

  classDef m1 fill:#dbeafe,stroke:#475569,color:#0f172a
  class AssistantGrants,FeatureSwitches,GymPolicies,GymSettings,MemberProfiles,Permissions,RefreshTokens,RolePermissions,Roles,PushDevices,Users,WorkspaceInvites,WorkspaceMemberships,Workspaces m1
  classDef m2 fill:#fef9c3,stroke:#475569,color:#0f172a
  class Dues,MemberSubscriptions,MembershipPlans,PaymentRecords m2
  classDef m3 fill:#dcfce7,stroke:#475569,color:#0f172a
  class Bookings,CoachAvailability,CoachTimeOff,Services,SessionSeries,Sessions,SpaceHours,Spaces m3
  classDef m4 fill:#ffedd5,stroke:#475569,color:#0f172a
  class Badges,CheckIns,DoublePointsWindows,LeaderboardEntries,LeaderboardSnapshots,Levels,MemberPoints,PointRules,PointTransactions,UserBadges m4
  classDef m5 fill:#fce7f3,stroke:#475569,color:#0f172a
  class ChallengeParticipants,ChallengeRewards,Challenges m5
  classDef m6 fill:#e0e7ff,stroke:#475569,color:#0f172a
  class ShopCategories,ShopItems,ShopReservations m6
  classDef m7 fill:#ccfbf1,stroke:#475569,color:#0f172a
  class CommentLikes,Comments,MediaAssets,PostLikes,Posts,StoryViews m7
  classDef m8 fill:#ede9fe,stroke:#475569,color:#0f172a
  class ConversationParticipants,Conversations,Messages,Partnerships,TrainTogetherRequests m8
  classDef m9 fill:#fee2e2,stroke:#475569,color:#0f172a
  class ModerationActions,ReportCases,Reports m9
  classDef m10 fill:#f3f4f6,stroke:#475569,color:#0f172a
  class ComebackCases,ComebackRules,NotificationRecipients,Notifications,OutboxEvents,UserNotifications m10
  classDef m11 fill:#fef3c7,stroke:#475569,color:#0f172a
  class AiUsageLogs,AssistantCitations,AssistantConversations,AssistantMessages,BuddySuggestions,CoachPlanItems,CoachPlans,EscalationRequests,KnowledgeChunks,KnowledgeDocuments,MemberProfileVectors m11
```

## Module 1 - Identity, gyms, roles
Starter tables plus NEW: GymSettings, GymPolicies, MemberProfiles, extra membership columns, and for gym discovery (M1.21) GymOpeningHours, GymAmenities and GymBlocks. PushDevices, Workspace.TimeZone and Workspace.LogoUrl already exist in the starter.

```mermaid
erDiagram
  %% MODULE 1 - Identity, gyms, roles, devices
  %% Starter tables keep their columns (shortened). NEW = added by this project (proposed).

  Users {
    uuid Id PK
    citext Email UK "nullable, unique where not deleted"
    varchar UsernameNormalized UK "nullable"
    varchar FirstName
    varchar LastName
    varchar ProfilePicUrl "nullable"
    varchar DateOfBirth "ddMMyyyy text"
    int Gender "Male or Female"
    bool EmailVerified
    bool IsActive
    bool IsDeleted "soft delete"
    bool IsPlatformAdmin
    bool IsAssistant
    uuid LastWorkspaceId FK "nullable, SetNull"
  }

  Workspaces {
    uuid Id PK
    varchar Name "the gym, one branch = one gym"
    int Kind "Personal or Managed"
    bool IsActive
  }

  GymSettings {
    uuid WorkspaceId PK, FK "NEW, one row per gym"
    varchar JoinCode UK "NEW, members sign up with it"
    bool JoinCodeActive "NEW"
    varchar CheckInQrToken UK "NEW, secret in the printed QR, regenerable"
    decimal Latitude "NEW, check-in location"
    decimal Longitude "NEW"
    int CheckInRadiusMeters "NEW, default 150"
    varchar Address "NEW"
    varchar Phone "NEW"
    text Description "NEW"
    int DeclineWaitDays "NEW, default 14, train together"
    int PartnerRequestExpiryDays "NEW, default 7"
    int DailyPointCap "v4.2, 300, fixed in V1 (no edit screen or endpoint), may become a gym setting later"
    int BookingCancelWindowHours "v4.2, default 12, member cancels freely until this many hours before"
    int NextReservationNumber "v4.2, default 1, taken with one atomic UPDATE per reservation"
    bool JoinRequiresApproval "v4.2, default true"
    bool IsListed "M1.21, default false, shown in the public directory"
    varchar City "M1.21, nullable, a code of the fixed city list"
    varchar Area "M1.21, nullable, free text, max 100"
    bool ShowPhone "M1.21, default false, Phone is public only when true"
  }

  GymOpeningHours {
    uuid Id PK "M1.21"
    uuid WorkspaceId FK
    int DayOfWeek "0 Sunday to 6 Saturday"
    time OpensAt "gym-local"
    time ClosesAt "gym-local, after OpensAt"
  }

  GymAmenities {
    uuid WorkspaceId PK, FK "M1.21"
    varchar Code PK "a code of the fixed amenity list"
  }

  GymBlocks {
    uuid WorkspaceId PK, FK "M1.21"
    uuid UserId PK, FK "the blocked person, cascade"
    uuid BlockedByUserId "no FK, staff who blocked"
    tstz BlockedAt
  }

  GymPolicies {
    uuid WorkspaceId PK, FK "NEW, written by platform admin only"
    bool AdminsCanManageRoles "NEW, default off"
    bool MembersSeeSameLevel "NEW"
    bool MembersSeeHigherLevel "NEW"
    bool MembersSeeLowerLevel "NEW"
  }

  WorkspaceMemberships {
    uuid Id PK
    uuid UserId FK "cascade"
    uuid WorkspaceId FK "cascade"
    uuid RoleId FK "restrict"
    varchar Status "v4.2, Pending, Active, Rejected, Left; M1.21 adds Cancelled; IsActive is true only when Active"
    varchar JoinSource "M1.21, Code or Directory, default Code"
    uuid ApprovedByUserId "v4.2, nullable, no FK, staff who approved or rejected"
    tstz ApprovedAt "v4.2, nullable, when it was approved or rejected"
    bool IsActive "false after leaving"
    tstz JoinedAt
    uuid InvitedByUserId "no FK"
    uuid ReferredByUserId "v4.2, nullable, no FK, member whose invite code was used"
    tstz LeftAt "NEW, nullable"
    bool HideRequestedByMember "NEW, asked when leaving"
    bool HideRequestedByGym "NEW, asked when leaving"
    tstz ContentHiddenAt "NEW, set when either says yes"
  }

  MemberProfiles {
    uuid WorkspaceMembershipId PK, FK "NEW, one per membership"
    varchar MemberNumber "NEW, nullable, for front desk"
    text Bio "NEW"
    text Goals "NEW, used by buddy matching"
    varchar ExperienceLevel "NEW, Beginner Intermediate Advanced"
    jsonb PreferredTimes "NEW, days and hours"
    bool LookingForPartner "NEW"
    bool ShowOnLeaderboard "NEW, default true"
    varchar InviteCode UK "v4.2, nullable, 10 chars, made on first use"
    bool PushEnabled "v4.2, default true, off = no push"
    bool InAppEnabled "v4.2, default true, off = hide social activity"
    uuid WorkspaceId FK "tenant"
  }

  Roles {
    uuid Id PK
    varchar Name UK "unique with WorkspaceId"
    varchar Description
    int Level "1 Admin, 2+ custom, 0 retired"
    uuid WorkspaceId FK "nullable, null = global template"
  }

  Permissions {
    uuid Id PK
    varchar Name UK "stable ids, see PermissionCatalog"
  }

  RolePermissions {
    uuid RoleId PK, FK
    uuid PermissionId PK, FK
  }

  WorkspaceInvites {
    uuid Id PK
    uuid WorkspaceId FK
    varchar Email
    uuid RoleId FK
    uuid InvitedByUserId "no FK"
    varchar TokenHash
    tstz ExpiresAt
    tstz AcceptedAt "nullable"
  }

  PushDevices {
    uuid Id PK "starter"
    uuid UserId FK "starter, cascade"
    varchar Token UK "starter, FCM token"
    varchar Platform "starter: web, android, ios"
    tstz LastSeenAt "starter"
  }

  RefreshTokens {
    uuid Id PK
    uuid UserId FK "cascade"
    varchar TokenHash UK
    uuid SessionId "stable across rotation"
    uuid CurrentWorkspaceId FK "SetNull"
    tstz ExpiresAt
    tstz RevokedAt "nullable"
  }

  AssistantGrants {
    uuid UserId FK
    uuid WorkspaceId FK
    uuid RoleId FK
  }

  MediaAssets {
    uuid Id PK "see module 7"
  }

  FeatureSwitches {
    varchar Key
    int Level "Platform, Organisation, Membership"
    uuid ScopeId "polymorphic, no FK"
    bool Enabled
  }

  Users ||--o{ WorkspaceMemberships : "joins gyms"
  Workspaces ||--o{ WorkspaceMemberships : "has members"
  Roles ||--o{ WorkspaceMemberships : "granted as"
  Workspaces |o--o{ Roles : "gym roles"
  Roles ||--o{ RolePermissions : has
  Permissions ||--o{ RolePermissions : "granted in"
  Workspaces ||--|| GymSettings : "configured by"
  Workspaces ||--o{ GymOpeningHours : "open at"
  Workspaces ||--o{ GymAmenities : offers
  Workspaces ||--o{ GymBlocks : blocks
  Users ||--o{ GymBlocks : "blocked in"
  Workspaces ||--|| GymPolicies : "governed by"
  WorkspaceMemberships ||--|| MemberProfiles : "described by"
  Workspaces ||--o{ WorkspaceInvites : issues
  Roles ||--o{ WorkspaceInvites : offers
  Users ||--o{ PushDevices : "push tokens"
  Users ||--o{ RefreshTokens : sessions
  Workspaces |o--o{ RefreshTokens : "current gym"
  Users ||--o{ AssistantGrants : holds
  Workspaces ||--o{ AssistantGrants : in
  Roles ||--o{ AssistantGrants : as
  Workspaces ||--o{ FeatureSwitches : "switched per gym"
  Workspaces |o--o{ Users : "last gym used"

  %% tenant links: every gym table belongs to one gym
  Workspaces ||--o{ MemberProfiles : "tenant"
```

## Module 2 - Memberships and accounting
Plans, subscriptions, dues, staff-recorded payments, receipts. V2, not built (moved from V1 on 2026-12-24, see decision 3; #432, #433).

```mermaid
erDiagram
  %% MODULE 2 - Memberships and accounting (V2, not built; see decision 3)
  %% Money is recorded by staff. No payments inside the app.
  %% Linked by UserId, so history stays after a member leaves the gym.

  Workspaces {
    uuid Id PK "module 1"
  }
  Users {
    uuid Id PK "module 1"
  }

  MembershipPlans {
    uuid Id PK
    uuid WorkspaceId FK
    varchar Name "Monthly, 3 months, Yearly"
    text Description
    int DurationDays
    decimal Price "numeric 18,2"
    bool IsActive
    int SortOrder
  }

  MemberSubscriptions {
    uuid Id PK
    uuid WorkspaceId FK
    uuid UserId FK
    uuid PlanId FK
    date StartsOn "gym local date"
    date ExpiresOn "gym local date"
    varchar Status "Active, Frozen, Expired, Cancelled"
    decimal PriceAtPurchase "price copy, plans can change later"
    decimal DiscountAmount
    uuid RecordedByUserId FK "staff who sold it"
    uuid RenewedFromId FK "nullable, previous subscription"
  }

  Dues {
    uuid Id PK
    uuid WorkspaceId FK
    uuid UserId FK
    uuid SubscriptionId FK "nullable"
    decimal Amount
    date DueOn "gym local date"
    varchar Status "Open, Paid, Overdue, Waived"
    uuid PaymentRecordId FK "nullable, set when paid"
  }

  PaymentRecords {
    uuid Id PK
    uuid WorkspaceId FK
    uuid UserId FK
    varchar Kind "Subscription, Shop, Service, Other"
    decimal Amount
    varchar Method "Cash, Card, Transfer, Other"
    tstz PaidAt
    varchar ReceiptNumber UK "unique per gym"
    uuid RecordedByUserId FK "staff"
    text Note
    uuid SubscriptionId FK "nullable"
    uuid BookingId FK "nullable, module 3"
  }

  ShopReservations {
    uuid Id PK "module 6"
  }
  Bookings {
    uuid Id PK "module 3"
  }

  Workspaces ||--o{ MembershipPlans : offers
  MembershipPlans ||--o{ MemberSubscriptions : "bought as"
  Workspaces ||--o{ MemberSubscriptions : "sold in"
  Users ||--o{ MemberSubscriptions : holds
  MemberSubscriptions |o--o| MemberSubscriptions : "renewed from"
  MemberSubscriptions ||--o{ Dues : "creates"
  Users ||--o{ Dues : owes
  PaymentRecords |o--o{ Dues : "settles"
  Users ||--o{ PaymentRecords : "paid by"
  Workspaces ||--o{ PaymentRecords : receives
  MemberSubscriptions |o--o{ PaymentRecords : "paid with"
  PaymentRecords |o--o| ShopReservations : "counter payment of"
  Bookings |o--o{ PaymentRecords : "service paid by"

  %% tenant links: every gym table belongs to one gym
  Workspaces ||--o{ Dues : "tenant"
```

## Module 3 - Services and booking
Spaces, hours, services, coach availability, series, sessions, bookings (8 statuses). Open: attendance by QR check-in vs staff marking.

```mermaid
erDiagram
  %% MODULE 3 - Services and booking (from the scheduling spec of 2026-12-04, names proposed)
  %% All tables carry WorkspaceId, audit columns and soft delete as the team rules say.

  Workspaces {
    uuid Id PK "module 1"
  }
  Users {
    uuid Id PK "module 1"
  }
  CheckIns {
    uuid Id PK "module 4"
  }
  CoachPlanItems {
    uuid Id PK "module 11"
  }

  Spaces {
    uuid Id PK
    uuid WorkspaceId FK
    varchar Name "studio, PT area, weight floor"
    int ConcurrentSessions "default 1"
    int SlotMinutes "nullable, fixed block length"
    bool IsActive
  }

  SpaceHours {
    uuid Id PK
    uuid SpaceId FK
    int DayOfWeek
    time OpensAt
    time ClosesAt
    uuid WorkspaceId FK "tenant"
  }

  Services {
    uuid Id PK
    uuid WorkspaceId FK
    varchar Name "Yoga class, PT 60 min"
    varchar Kind "Class or Personal, added"
    text Description
    int DurationMinutes
    int DefaultCapacity "PT = 1"
    bool RequiresCoach
    bool RequiresApproval "per service"
    decimal Price "shown only"
    bool IsActive
  }

  CoachAvailability {
    uuid Id PK
    uuid WorkspaceId FK
    uuid CoachUserId FK
    int DayOfWeek
    time StartTime "gym local time"
    time EndTime
  }

  CoachTimeOff {
    uuid Id PK
    uuid WorkspaceId FK
    uuid CoachUserId FK
    tstz StartsAt
    tstz EndsAt
    varchar Reason
  }

  SessionSeries {
    uuid Id PK
    uuid WorkspaceId FK
    uuid ServiceId FK
    uuid CoachUserId FK
    uuid SpaceId FK "nullable"
    int DayOfWeek
    time StartTime
    date RepeatUntil
    date GeneratedThrough "nullable, last date the series job handled"
  }

  Sessions {
    uuid Id PK
    uuid WorkspaceId FK
    uuid ServiceId FK
    uuid CoachUserId FK "nullable if no coach needed"
    uuid SpaceId FK "nullable"
    uuid SeriesId FK "nullable"
    tstz StartsAt "UTC"
    tstz EndsAt "UTC"
    int Capacity
    varchar Status "Scheduled, Cancelled, Done"
  }

  Bookings {
    uuid Id PK
    uuid WorkspaceId FK
    uuid SessionId FK
    uuid MemberUserId FK "UserId, history stays after leaving"
    varchar Status "8 statuses, see below"
    uuid DecidedByUserId FK "nullable"
    tstz DecidedAt "nullable"
    text Note
    varchar Source "Member or AiCoach, added"
    uuid CheckInId FK "nullable, attendance = member accepted check-in that day, staff can still mark by hand"
    tstz Reminder24hFor "nullable, session start the 24h reminder was sent for"
    tstz Reminder1hFor "nullable, same for 1h"
  }

  Workspaces ||--o{ Spaces : has
  Spaces ||--o{ SpaceHours : "open during"
  Workspaces ||--o{ Services : offers
  Users ||--o{ CoachAvailability : "coach sets"
  Users ||--o{ CoachTimeOff : "coach takes"
  Services ||--o{ SessionSeries : "repeats as"
  Users ||--o{ SessionSeries : coaches
  Spaces |o--o{ SessionSeries : hosts
  Services ||--o{ Sessions : "scheduled as"
  Users |o--o{ Sessions : coaches
  Spaces |o--o{ Sessions : hosts
  SessionSeries |o--o{ Sessions : generates
  Sessions ||--o{ Bookings : "requested for"
  Users ||--o{ Bookings : requests
  CheckIns |o--o{ Bookings : "proves attendance"
  CoachPlanItems |o--o| Bookings : "creates request"

  %% Booking statuses (v4.2, 2026-12-13):
  %% Requested, Approved, Rejected, Withdrawn, CancelRequested, Cancelled, Attended, NoShow
  %% old names (spec 2026-12-04): CancellationRequested, CancelledByStaff

  %% tenant links: every gym table belongs to one gym
  Workspaces ||--o{ SpaceHours : "tenant"
  Workspaces ||--o{ CoachAvailability : "tenant"
  Workspaces ||--o{ CoachTimeOff : "tenant"
  Workspaces ||--o{ SessionSeries : "tenant"
  Workspaces ||--o{ Sessions : "tenant"
  Workspaces ||--o{ Bookings : "tenant"
```

## Module 4 - Check-in, points, badges, leaderboards
QR plus location check-in, point rules, ledger, levels, 8 global badges, snapshots.

```mermaid
erDiagram
  %% MODULE 4 - Check-in, points, levels, badges, leaderboards
  %% One QR per gym plus a location check. One accepted check-in per member per gym per local day.
  %% Points are a ledger: balance is the sum, never edited by hand.

  Workspaces {
    uuid Id PK "module 1"
  }
  Users {
    uuid Id PK "module 1"
  }
  Challenges {
    uuid Id PK "module 5"
  }

  CheckIns {
    uuid Id PK
    uuid WorkspaceId FK
    uuid UserId FK
    tstz CheckedInAt "UTC"
    date LocalDate "gym local date, unique with gym and user when Accepted"
    varchar Status "Accepted or Refused"
    varchar RefusalReason "LocationDenied, TooFar, QrInvalid, AlreadyToday, nullable"
    varchar Method "Qr or StaffCorrection"
    decimal Latitude "nullable"
    decimal Longitude "nullable"
    int DistanceMeters "nullable"
    uuid CorrectedByUserId FK "nullable, staff exception"
    text CorrectionReason "nullable, logged"
  }

  PointRules {
    uuid Id PK
    uuid WorkspaceId FK
    varchar Code "CheckIn, Streak3, Streak4, Streak5, Comeback14, ChallengeTop3, BuddyDay, Visit6, Visit7 (seeded, IsEnabled false), Referral (T3)"
    int Points "gym can change"
    bool IsEnabled "gym can switch"
  }

  DoublePointsWindows {
    uuid Id PK
    uuid WorkspaceId FK
    varchar Name
    tstz StartsAt
    tstz EndsAt
    int Multiplier "default 2"
  }

  PointTransactions {
    uuid Id PK
    uuid WorkspaceId FK
    uuid UserId FK
    int Points "plus earns, minus spends"
    int OriginalPoints "v4.2, nullable, set only when the daily cap cut the points"
    decimal Multiplier "v4.2, nullable, 2 inside a double-points window"
    varchar Reason "Rule, ShopSpend, ShopRefund, StaffAward, ChallengeBonus"
    varchar Note "v4.2, nullable, max 200, text typed by staff for adjustments and check-in corrections"
    uuid RuleId FK "nullable"
    varchar SourceType "polymorphic, no FK"
    uuid SourceId "polymorphic, no FK"
    uuid AwardedByUserId FK "nullable, Manager or Admin only"
    varchar IdempotencyKey UK "stops jobs from paying twice"
    tstz OccurredAt
  }

  MemberPoints {
    uuid WorkspaceId PK, FK
    uuid UserId PK, FK
    int Balance "stored count"
    int LifetimePoints "stored count"
    int LevelNumber FK "from Levels"
    int StreakWeeks
    int BestStreakWeeks "v4.2"
    date StreakWeekStart "v4.2, gym-local Monday of the last week counted"
    int EarnedToday "v4.2, earned points on EarnedTodayDate"
    date EarnedTodayDate "v4.2, gym-local date"
    date LastCheckInDate
  }

  Levels {
    int LevelNumber PK "global, fixed by platform"
    varchar Name
    int MinLifetimePoints
  }

  Badges {
    uuid Id PK "global, 8 badges fixed by platform"
    varchar Code UK "FirstStep, Regular, IronHabit, Comeback, TrainingBuddy, Recruiter, Challenger, Podium"
    varchar Name
    text Description
    varchar IconKey
  }

  UserBadges {
    uuid Id PK
    uuid WorkspaceId FK
    uuid UserId FK
    uuid BadgeId FK
    tstz AwardedAt "unique with gym, user, badge"
  }

  LeaderboardSnapshots {
    uuid Id PK
    uuid WorkspaceId FK
    varchar Period "Month"
    date PeriodStart "gym local date"
    date PeriodEnd
    tstz ClosedAt
  }

  LeaderboardEntries {
    uuid Id PK
    uuid SnapshotId FK
    uuid UserId FK
    int Rank "ties share a rank"
    int Points
    uuid WorkspaceId FK "tenant"
  }

  Workspaces ||--o{ CheckIns : receives
  Users ||--o{ CheckIns : "scans QR"
  Workspaces ||--o{ PointRules : "per gym values"
  Workspaces ||--o{ DoublePointsWindows : schedules
  PointRules |o--o{ PointTransactions : "earned by"
  Users ||--o{ PointTransactions : "ledger of"
  Workspaces ||--o{ PointTransactions : holds
  Users ||--o{ MemberPoints : "summary of"
  Workspaces ||--o{ MemberPoints : "per gym"
  Levels ||--o{ MemberPoints : "reached"
  Badges ||--o{ UserBadges : "awarded as"
  Users ||--o{ UserBadges : earns
  Workspaces ||--o{ UserBadges : "in gym"
  Workspaces ||--o{ LeaderboardSnapshots : "monthly close"
  LeaderboardSnapshots ||--o{ LeaderboardEntries : ranks
  Users ||--o{ LeaderboardEntries : "ranked as"
  Challenges |o--o{ PointTransactions : "bonus from"

  %% tenant links: every gym table belongs to one gym
  Workspaces ||--o{ LeaderboardEntries : "tenant"
```

## Module 5 - Challenges
Challenges, rank rewards (1 to 3), participants.

```mermaid
erDiagram
  %% MODULE 5 - Challenges
  %% Top 3 bonuses are higher than 30 points (decision). Bonus is paid through the points ledger (module 4).

  Workspaces {
    uuid Id PK "module 1"
  }
  Users {
    uuid Id PK "module 1"
  }
  Badges {
    uuid Id PK "module 4"
  }
  PointTransactions {
    uuid Id PK "module 4"
  }

  Challenges {
    uuid Id PK
    uuid WorkspaceId FK
    varchar Title
    text Description
    varchar Metric "V1: CheckIns only. Points, Sessions are P2"
    tstz StartsAt
    tstz EndsAt
    varchar Status "Draft, Active, Ended"
    uuid CreatedByUserId FK "staff"
    uuid MediaAssetId FK "nullable, cover image"
  }

  ChallengeRewards {
    uuid Id PK
    uuid ChallengeId FK
    int Rank "1, 2, 3"
    int BonusPoints "more than 30"
    uuid BadgeId FK "nullable, Podium"
    uuid WorkspaceId FK "tenant"
  }

  ChallengeParticipants {
    uuid Id PK
    uuid ChallengeId FK
    uuid UserId FK "unique with ChallengeId"
    tstz JoinedAt
    int Score "stored count, updated by job"
    int FinalRank "nullable until ended"
    uuid RewardTransactionId FK "nullable, set when bonus paid"
    uuid WorkspaceId FK "tenant"
  }

  Workspaces ||--o{ Challenges : runs
  Users ||--o{ Challenges : creates
  Challenges ||--o{ ChallengeRewards : "pays"
  Badges |o--o{ ChallengeRewards : "awards"
  Challenges ||--o{ ChallengeParticipants : "joined by"
  Users ||--o{ ChallengeParticipants : joins
  PointTransactions |o--o| ChallengeParticipants : "bonus paid as"

  %% tenant links: every gym table belongs to one gym
  Workspaces ||--o{ ChallengeRewards : "tenant"
  Workspaces ||--o{ ChallengeParticipants : "tenant"
```

## Module 6 - Gym shop
Categories, items, reservations. Pay at the counter or with points.

```mermaid
erDiagram
  %% MODULE 6 - Gym shop (reserve, then pay at the counter or with points)
  %% No pickup time slots. No in-app payments. Staff record the money in module 2.

  Workspaces {
    uuid Id PK "module 1"
  }
  Users {
    uuid Id PK "module 1"
  }
  MediaAssets {
    uuid Id PK "module 7"
  }
  PointTransactions {
    uuid Id PK "module 4"
  }
  PaymentRecords {
    uuid Id PK "module 2"
  }

  ShopCategories {
    uuid Id PK
    uuid WorkspaceId FK
    varchar Name "Shakes, Snacks, Supplements, Merchandise"
    int SortOrder
    bool IsActive
  }

  ShopItems {
    uuid Id PK
    uuid WorkspaceId FK
    uuid CategoryId FK
    varchar Name
    text Description
    uuid MediaAssetId FK "nullable"
    decimal Price "counter price"
    int PointsPrice "nullable, set = can be bought with points"
    bool TrackStock "proposed"
    int StockQuantity "nullable, proposed"
    int MaxPerReservation "v4.2, default 3"
    int ReservationValidHours "set by staff, default 48"
    bool MemberMayCancel "set when the item is created"
    bool IsActive
  }

  ShopReservations {
    uuid Id PK
    uuid WorkspaceId FK
    int ReservationNumber "v4.2, counts up per gym, unique with WorkspaceId, shown as R-0042"
    uuid UserId FK
    uuid ItemId FK
    int Quantity
    varchar Status "Reserved, Collected, Cancelled, Expired"
    varchar PayWith "Counter or Points"
    int PointsSpent "0 when paid at the counter"
    uuid SpendTransactionId FK "nullable, points taken at reservation"
    tstz ReservedAt
    tstz ExpiresAt "ReservedAt plus valid hours"
    tstz CollectedAt "nullable"
    uuid HandledByUserId FK "nullable, staff"
    uuid PaymentRecordId FK "nullable, set when paid at the counter"
  }

  Workspaces ||--o{ ShopCategories : has
  ShopCategories ||--o{ ShopItems : groups
  Workspaces ||--o{ ShopItems : sells
  MediaAssets |o--o{ ShopItems : "item photo"
  ShopItems ||--o{ ShopReservations : "reserved as"
  Users ||--o{ ShopReservations : reserves
  PointTransactions |o--o| ShopReservations : "points taken by"
  PaymentRecords |o--o| ShopReservations : "paid by"

  %% tenant links: every gym table belongs to one gym
  Workspaces ||--o{ ShopReservations : "tenant"
```

## Module 7 - Social feed
Posts (Post, Reel, Story), comments (one reply level), likes, story views, media. No follows.

```mermaid
erDiagram
  %% MODULE 7 - Social feed (decision D: Posts holds Post, Reel and Story; Comments holds comments and replies)
  %% Every post belongs to a gym, never to a profile. Every active member of the gym sees all gym posts. No follows.
  %% One image or one video per post, no carousels. Video 60 seconds max, checked on app and backend.
  %% Sizes: images 1080x1080 or 1080x1440, reels and stories 1080x1920.

  Workspaces {
    uuid Id PK "module 1"
  }
  Users {
    uuid Id PK "module 1"
  }

  MediaAssets {
    uuid Id PK
    uuid WorkspaceId FK
    uuid OwnerUserId FK
    varchar Kind "Image, Video or Document (PDF, knowledge base only)"
    varchar Status "Pending, Uploaded, Processing, Ready, Failed"
    varchar ObjectKey "Cloudflare R2 key"
    varchar ThumbnailKey "nullable"
    varchar MimeType
    bigint SizeBytes
    int Width
    int Height
    int DurationSeconds "nullable, videos, max 60"
    varchar MultipartUploadId "nullable, large videos"
    int AttemptCount "worker retries"
    varchar FailureReason "nullable"
    tstz ReadyAt "nullable"
  }

  Posts {
    uuid Id PK
    uuid WorkspaceId FK
    uuid AuthorUserId FK
    varchar Type "Post, Reel, Story"
    text Caption "nullable"
    uuid MediaAssetId FK "nullable, visible only when media is Ready"
    varchar Status "Pending, Published, Hidden, Expired, Deleted"
    varchar HiddenReason "nullable, Moderation or MemberLeft"
    tstz ExpiresAt "nullable, stories: created + 24h, hourly job sets Expired, R2 media deleted 7 days later"
    int LikeCount "stored count, not for stories"
    int CommentCount "stored count, not for stories"
    int ViewCount "stored count, stories and reels"
  }

  Comments {
    uuid Id PK
    uuid WorkspaceId FK
    uuid PostId FK
    uuid AuthorUserId FK
    uuid ParentCommentId FK "nullable, one reply level only"
    text Body "text only in v1"
    varchar Status "Published, Hidden, Deleted"
    int LikeCount "stored count"
    int ReplyCount "stored count"
    uuid MediaAssetId FK "V2, image in comment"
  }

  PostLikes {
    uuid PostId PK, FK
    uuid UserId PK, FK
    tstz CreatedAt
    uuid WorkspaceId FK "tenant"
  }

  CommentLikes {
    uuid CommentId PK, FK
    uuid UserId PK, FK
    tstz CreatedAt
    uuid WorkspaceId FK "tenant"
  }

  StoryViews {
    uuid PostId PK, FK "Type is Story"
    uuid ViewerUserId PK, FK
    tstz ViewedAt
    uuid WorkspaceId FK "tenant"
  }

  Workspaces ||--o{ Posts : "gym feed"
  Users ||--o{ Posts : authors
  MediaAssets |o--o| Posts : "one media"
  Users ||--o{ MediaAssets : uploads
  Workspaces ||--o{ MediaAssets : "stored for"
  Posts ||--o{ Comments : "has, not stories"
  Comments |o--o{ Comments : "replies, one level"
  Users ||--o{ Comments : writes
  MediaAssets |o--o| Comments : "V2 image"
  Posts ||--o{ PostLikes : "liked by"
  Users ||--o{ PostLikes : likes
  Comments ||--o{ CommentLikes : "liked by"
  Users ||--o{ CommentLikes : likes
  Posts ||--o{ StoryViews : "seen in"
  Users ||--o{ StoryViews : views

  %% tenant links: every gym table belongs to one gym
  Workspaces ||--o{ Comments : "tenant"
  Workspaces ||--o{ PostLikes : "tenant"
  Workspaces ||--o{ CommentLikes : "tenant"
  Workspaces ||--o{ StoryViews : "tenant"
```

## Module 8 - Chat and train together
Direct chats, one General channel per gym, train-together requests and partnerships.

```mermaid
erDiagram
  %% MODULE 8 - Chat (direct messages and one General channel per gym) and train together
  %% Messages stay in our PostgreSQL. Text only in v1, 2000 characters max, no editing in v1.
  %% Live delivery uses SignalR, one group per gym.

  Workspaces {
    uuid Id PK "module 1"
  }
  Users {
    uuid Id PK "module 1"
  }
  Posts {
    uuid Id PK "module 7"
  }

  Conversations {
    uuid Id PK
    uuid WorkspaceId FK
    varchar Type "Direct (partners only) or GymChannel"
    varchar Name "General for the gym channel, nullable for Direct"
    varchar DirectKey "sorted user ids, unique per gym for Direct"
    varchar Status "Open or ReadOnly"
    tstz ClosedAt "nullable, set when a partnership ends"
  }

  ConversationParticipants {
    uuid ConversationId PK, FK
    uuid UserId PK, FK
    tstz JoinedAt
    tstz LastReadAt "seen ticks come from this"
    bool IsMuted
    tstz LeftAt "nullable"
    uuid WorkspaceId FK "tenant"
  }

  Messages {
    uuid Id PK
    uuid WorkspaceId FK
    uuid ConversationId FK
    uuid SenderUserId FK
    text Body "max 2000 characters, kept in v1, body blanked 30 days after delete"
    uuid ReplyToStoryId FK "nullable, story reply, only if the two are partners"
    varchar Status "Sent, Deleted, Hidden"
    tstz SentAt
    tstz DeletedAt "nullable, shows as deleted"
  }

  TrainTogetherRequests {
    uuid Id PK
    uuid WorkspaceId FK
    uuid RequesterUserId FK
    uuid TargetUserId FK
    text Message
    tstz SuggestedTime "nullable, one proposed date and time in UTC; null = own preferred times"
    varchar Status "Pending, Accepted, Declined, Expired, Cancelled"
    tstz ExpiresAt "created plus gym request expiry days"
    tstz RespondedAt "nullable, decline wait counts from here"
  }

  Partnerships {
    uuid Id PK
    uuid WorkspaceId FK
    uuid RequestId FK "unique"
    uuid UserAId FK "smaller id"
    uuid UserBId FK
    uuid ConversationId FK "unique, partner chat"
    varchar Status "Active or Ended"
    tstz StartedAt
    tstz EndedAt "nullable"
    uuid EndedByUserId FK "nullable, either partner can end alone"
  }

  Workspaces ||--o{ Conversations : hosts
  Conversations ||--o{ ConversationParticipants : has
  Users ||--o{ ConversationParticipants : "takes part"
  Conversations ||--o{ Messages : holds
  Users ||--o{ Messages : sends
  Posts |o--o{ Messages : "story reply to"
  Users ||--o{ TrainTogetherRequests : sends
  Users ||--o{ TrainTogetherRequests : receives
  TrainTogetherRequests ||--o| Partnerships : "accepted into"
  Users ||--o{ Partnerships : "partner A"
  Users ||--o{ Partnerships : "partner B"
  Partnerships ||--|| Conversations : "has chat"

  %% tenant links: every gym table belongs to one gym
  Workspaces ||--o{ ConversationParticipants : "tenant"
  Workspaces ||--o{ Messages : "tenant"
  Workspaces ||--o{ TrainTogetherRequests : "tenant"
  Workspaces ||--o{ Partnerships : "tenant"
```

## Module 9 - Reports and moderation
One case per reported item, reports with text copy, staff actions. Blocking is V2.

```mermaid
erDiagram
  %% MODULE 9 - Reports and moderation
  %% One case per reported item. A case points to exactly one of Post, Comment or Message (check constraint).
  %% Each report keeps a copy of the reported text. Blocking users is V2.

  Workspaces {
    uuid Id PK "module 1"
  }
  Users {
    uuid Id PK "module 1"
  }
  Posts {
    uuid Id PK "module 7"
  }
  Comments {
    uuid Id PK "module 7"
  }
  Messages {
    uuid Id PK "module 8"
  }

  ReportCases {
    uuid Id PK
    uuid WorkspaceId FK
    varchar TargetType "Post, Comment, Message"
    uuid PostId FK "nullable, exactly one of the three is set"
    uuid CommentId FK "nullable"
    uuid MessageId FK "nullable"
    uuid ReportedUserId FK "owner of the content"
    varchar Status "Open, InReview, Resolved, Dismissed"
    int ReportCount "stored count"
    tstz FirstReportedAt
    tstz ResolvedAt "nullable"
    uuid ResolvedByUserId FK "nullable"
  }

  Reports {
    uuid Id PK
    uuid CaseId FK
    uuid ReporterUserId FK "unique with CaseId"
    varchar Reason "Spam, Harassment, Inappropriate, Other"
    text Details "nullable"
    text ReportedTextCopy "copy of the text when reported"
    tstz CreatedAt
    uuid WorkspaceId FK "tenant"
  }

  ModerationActions {
    uuid Id PK
    uuid CaseId FK
    uuid ActionByUserId FK "staff"
    varchar Action "HideContent, RemoveContent, RestoreContent, WarnMember, Dismiss"
    text Note
    tstz CreatedAt
    uuid WorkspaceId FK "tenant"
  }

  Workspaces ||--o{ ReportCases : "moderates"
  Posts |o--o{ ReportCases : "or"
  Comments |o--o{ ReportCases : "or"
  Messages |o--o{ ReportCases : "or"
  Users ||--o{ ReportCases : "content owner"
  ReportCases ||--o{ Reports : "filed as"
  Users ||--o{ Reports : files
  ReportCases ||--o{ ModerationActions : "decided by"
  Users ||--o{ ModerationActions : takes

  %% tenant links: every gym table belongs to one gym
  Workspaces ||--o{ Reports : "tenant"
  Workspaces ||--o{ ModerationActions : "tenant"
```

## Module 10 - Notifications, outbox, Comeback Engine
Starter notifications (+ NEW WorkspaceId), outbox events, Comeback Engine (rule based, no AI).

```mermaid
erDiagram
  %% MODULE 10 - Notifications, outbox events and the Comeback Engine
  %% Notifications are in-app only in v1 (plus push through PushDevices). Starter tables keep their shape.
  %% Comeback Engine is rule based: detect, staff approve, track 14 days, with a holdout group. No AI inside.

  Workspaces {
    uuid Id PK "module 1"
  }
  Users {
    uuid Id PK "module 1"
  }
  CheckIns {
    uuid Id PK "module 4"
  }

  Notifications {
    uuid Id PK "starter"
    varchar Title
    text Body
    int Type
    int Channels
    int TargetScope
    uuid CreatedByUserId "no FK"
    varchar EntityType "NEW, nullable, what opens when tapped"
    uuid EntityId "NEW, nullable"
    uuid WorkspaceId FK "NEW tenant column"
  }

  NotificationRecipients {
    uuid NotificationId FK "starter"
    int RecipientType
    uuid RecipientId "polymorphic, no FK"
    uuid WorkspaceId FK "NEW tenant column"
  }

  UserNotifications {
    uuid NotificationId FK "starter"
    uuid UserId FK
    tstz ReadAt "nullable"
    tstz ArchivedAt "nullable"
    uuid WorkspaceId FK "NEW tenant column"
  }

  OutboxEvents {
    uuid Id PK "NEW"
    uuid WorkspaceId "NEW, nullable, no FK"
    varchar Type "PostCreated, BookingApproved, CheckInAccepted ..."
    varchar AggregateType "NEW"
    uuid AggregateId "NEW"
    jsonb Payload "NEW"
    tstz OccurredAt "NEW"
    tstz ProcessedAt "NEW, nullable"
    int Attempts "NEW"
    tstz NextAttemptAt "NEW"
    text LastError "NEW, nullable"
  }

  ComebackRules {
    uuid Id PK "NEW"
    uuid WorkspaceId FK
    varchar Name
    int InactiveDays "default 14"
    int MinStreakWeeks "default 2"
    int LookbackDays "default 56"
    int CooldownDays "default 30"
    text MessageTemplate "sent after staff approve"
    int HoldoutPercent "members who get no message, for proof"
    bool IsEnabled
  }

  ComebackCases {
    uuid Id PK "NEW"
    uuid WorkspaceId FK
    uuid UserId FK
    uuid RuleId FK
    tstz DetectedAt
    date LastCheckInDate "gym local date"
    varchar StudyGroup "Treatment or Holdout"
    varchar Status "PendingApproval, Approved, Rejected, Sent, Tracking, Returned, NotReturned"
    uuid ApprovedByUserId FK "nullable, staff"
    tstz ApprovedAt "nullable"
    uuid NotificationId FK "nullable, message sent"
    tstz TrackingEndsAt "14 days after send or detection"
    uuid ReturnCheckInId FK "nullable, first check-in after detection"
  }

  Notifications ||--o{ NotificationRecipients : targets
  Notifications ||--o{ UserNotifications : "delivered as"
  Users ||--o{ UserNotifications : receives
  Workspaces ||--o{ ComebackRules : configures
  ComebackRules ||--o{ ComebackCases : detects
  Workspaces ||--o{ ComebackCases : "in gym"
  Users ||--o{ ComebackCases : "about member"
  Notifications |o--o| ComebackCases : "outreach message"
  CheckIns |o--o| ComebackCases : "return proof"

  %% tenant links: every gym table belongs to one gym
  Workspaces ||--o{ Notifications : "tenant"
  Workspaces ||--o{ NotificationRecipients : "tenant"
  Workspaces ||--o{ UserNotifications : "tenant"
  Workspaces ||--o{ OutboxEvents : "tenant"
```

## Module 11 - AI
Knowledge base with vectors, assistant with citations, escalation, buddy matching, coach plans, usage logs.

```mermaid
erDiagram
  %% MODULE 11 - AI (tables stay empty until the AI features start; no data collected now)
  %% RAG Gym Assistant with citations and staff escalation, buddy matching with explanation, AI coach that creates booking requests.
  %% pgvector with an HNSW index, hybrid search (vector plus PostgreSQL text search), every search filtered by WorkspaceId.
  %% Traces and prompts are monitored in Langfuse (TraceId columns link to it). Models through OpenRouter.

  Workspaces {
    uuid Id PK "module 1"
  }
  Users {
    uuid Id PK "module 1"
  }
  MediaAssets {
    uuid Id PK "module 7"
  }
  Services {
    uuid Id PK "module 3"
  }
  Sessions {
    uuid Id PK "module 3"
  }
  Bookings {
    uuid Id PK "module 3"
  }

  KnowledgeDocuments {
    uuid Id PK
    uuid WorkspaceId FK
    varchar Title
    varchar SourceType "Upload, Text, Faq, Policy"
    uuid MediaAssetId FK "nullable, uploaded file"
    text Content
    varchar Language "en or ar"
    varchar ContentHash "re-index only when changed"
    varchar Status "Draft, Indexing, Indexed, Failed"
    tstz IndexedAt "nullable"
    uuid CreatedByUserId FK
  }

  KnowledgeChunks {
    uuid Id PK
    uuid WorkspaceId FK "filtered on every search"
    uuid DocumentId FK
    int ChunkIndex
    text Content "about 500 tokens with overlap"
    int TokenCount
    vector Embedding "pgvector, HNSW index"
    tsvector SearchText "PostgreSQL text search"
    varchar EmbeddingModel
  }

  AssistantConversations {
    uuid Id PK
    uuid WorkspaceId FK
    uuid UserId FK
    varchar Title
    varchar Status "Open, Escalated, Closed"
  }

  AssistantMessages {
    uuid Id PK
    uuid ConversationId FK
    varchar Role "User, Assistant, Staff"
    text Content
    decimal TopScore "nullable, best chunk score, weak means escalate"
    varchar Model "nullable"
    int PromptTokens "nullable"
    int CompletionTokens "nullable"
    varchar TraceId "nullable, Langfuse"
    tstz CreatedAt
    uuid WorkspaceId FK "tenant"
  }

  AssistantCitations {
    uuid Id PK
    uuid MessageId FK
    uuid ChunkId FK
    int Rank
    decimal Score
    uuid WorkspaceId FK "tenant"
  }

  EscalationRequests {
    uuid Id PK
    uuid WorkspaceId FK
    uuid ConversationId FK
    uuid RequestedByUserId FK
    uuid QuestionMessageId FK "nullable, the member's escalated message"
    varchar Reason "LowConfidence or UserAsked"
    varchar Status "Open, Answered, Closed"
    uuid AssignedToUserId FK "nullable, staff"
    text DraftReply "nullable, AI draft for staff"
    uuid AnswerMessageId FK "nullable"
    tstz AnsweredAt "nullable"
  }

  MemberProfileVectors {
    uuid WorkspaceId PK, FK
    uuid UserId PK, FK
    vector Embedding "from goals, level, times"
    varchar ProfileHash "re-embed only when the profile changes"
    tstz UpdatedAt
  }

  BuddySuggestions {
    uuid Id PK
    uuid WorkspaceId FK
    uuid UserId FK
    uuid SuggestedUserId FK
    decimal Score
    text Explanation "AI, why you match"
    jsonb SharedFactors
    varchar Status "New, Viewed, Requested, Dismissed"
    varchar TraceId "nullable"
    tstz ExpiresAt
  }

  CoachPlans {
    uuid Id PK
    uuid WorkspaceId FK
    uuid UserId FK
    text Goal
    text Summary
    varchar Status "Draft, Accepted, Declined"
    varchar TraceId "nullable"
  }

  CoachPlanItems {
    uuid Id PK
    uuid PlanId FK
    int SortOrder
    uuid ServiceId FK "nullable, from the gym own classes and PT"
    uuid SessionId FK "nullable"
    uuid BookingId FK "nullable, request created by tool call"
    text Note
    uuid WorkspaceId FK "tenant"
  }

  AiUsageLogs {
    uuid Id PK
    uuid WorkspaceId FK
    uuid UserId FK "nullable"
    varchar Feature "Assistant, Buddy, Coach, Embedding"
    varchar Model
    int PromptTokens
    int CompletionTokens
    decimal CostUsd
    int LatencyMs
    bool Success
    varchar TraceId "nullable"
    tstz CreatedAt
  }

  Workspaces ||--o{ KnowledgeDocuments : "gym knowledge"
  MediaAssets |o--o{ KnowledgeDocuments : "uploaded file"
  KnowledgeDocuments ||--o{ KnowledgeChunks : "split into"
  Users ||--o{ AssistantConversations : asks
  AssistantConversations ||--o{ AssistantMessages : holds
  AssistantMessages ||--o{ AssistantCitations : cites
  KnowledgeChunks ||--o{ AssistantCitations : "cited as"
  AssistantConversations ||--o{ EscalationRequests : "escalated as"
  Users ||--o{ EscalationRequests : "staff answers"
  AssistantMessages |o--o| EscalationRequests : "staff answer"
  AssistantMessages |o--o{ EscalationRequests : "question"
  Users ||--o| MemberProfileVectors : "profile vector"
  Users ||--o{ BuddySuggestions : "gets"
  Users ||--o{ BuddySuggestions : "suggested as"
  Users ||--o{ CoachPlans : "plan for"
  CoachPlans ||--o{ CoachPlanItems : "made of"
  Services |o--o{ CoachPlanItems : uses
  Sessions |o--o{ CoachPlanItems : uses
  Bookings |o--o| CoachPlanItems : "created from"
  Workspaces ||--o{ AiUsageLogs : "token cost"

  %% tenant links: every gym table belongs to one gym
  Workspaces ||--o{ KnowledgeChunks : "tenant"
  Workspaces ||--o{ AssistantConversations : "tenant"
  Workspaces ||--o{ AssistantMessages : "tenant"
  Workspaces ||--o{ AssistantCitations : "tenant"
  Workspaces ||--o{ EscalationRequests : "tenant"
  Workspaces ||--o{ MemberProfileVectors : "tenant"
  Workspaces ||--o{ BuddySuggestions : "tenant"
  Workspaces ||--o{ CoachPlans : "tenant"
  Workspaces ||--o{ CoachPlanItems : "tenant"
```

## Decisions taken (my recommendations, adopted on your request 2026-12-06)
1. **Attendance** = the member's accepted QR check-in on that day (`Bookings.CheckInId`). Staff can still mark or correct by hand (check-in Method `StaffCorrection`). The scheduling spec doc must be updated to match.
2. **Buddy session (train together)** = both partners have an accepted check-in in the same gym on the same gym-local day. No new table. A point rule `BuddyDay` gives points once per partnership per day (idempotency key = partnership id + date). The TrainingBuddy badge counts these days.
3. **Accounting (module 2) moves to V2** (team decision, 2026-12-24; it stayed in v1 until then). The tables stay as drawn: plans, subscriptions, dues, payments recorded by staff, receipts. No in-app payments. None of them is built in V1, and the migration `TurnAccountingOffByDefault` (#434) switches `gym.accounting` off at platform level, so its pages stay hidden. Tables: #432 and #433.
4. **Message retention**: v1 keeps all messages. A deleted message keeps its row, and its body is blanked 30 days after deletion. A retention setting per gym is V2.
5. **.NET version**: the repo targets .NET 11 everywhere (all csproj files and the Docker images, checked). Docs and project notes use .NET 11.
6. **Gym timezone**: the starter field `Workspace.TimeZone` (IANA id, e.g. Asia/Beirut), required for gyms. Every daily rule (one check-in per day, streaks, leaderboards, comeback days) uses the gym-local date; stored times stay UTC.
7. **Story cleanup**: a story lives 24 hours (`ExpiresAt`). An hourly background job sets `Status = Expired` (hidden from the feed). The media file in R2 is deleted 7 days later. Same hosted-service pattern as the starter's data retention service.
8. **WorkspaceId on the starter notification tables**: yes, added. It is a small starter change: port it back as one isolated `fix(starter):` commit.

## Changes in v4.2 (P.5, 2026-12-16)
1. **Invite code: a column, not a table.** `MemberProfiles.InviteCode` is made on first use. Member codes are 10 characters and gym codes 8, so they never clash. `POST /gyms/join` accepts either kind; a member code joins that member's gym and stores `WorkspaceMemberships.ReferredByUserId`. The code of a member who left gives the same 404 `Gym.InvalidJoinCode`. The Recruiter badge counts `ReferredByUserId`. `InvitedByUserId` stays for staff invites.
2. **Notification switches.** One pair per gym on `MemberProfiles` (`PushEnabled`, `InAppEnabled`), default true. `PushEnabled` off = no push at all; every notification still appears in the in-app list. `InAppEnabled` off = likes, comments, new posts, badges and challenge results are not added to the list; everything else always is. F03 stores them (M1.5-B), M10.0-B adds the columns, M10.3-B enforces them. The starter `NotificationSettings` table is not used.
3. **Comeback rule.** A member is a candidate when the last accepted check-in is 14+ days old (gym-local date) AND they had a streak of 2+ consecutive weeks in the 56 days before it, using the points streak week definition. Skip staff, members who left, members with an open case, and members who had a case in the last 30 days (`MinStreakWeeks`, `LookbackDays`, `CooldownDays` replace `MinVisitsBefore`).
4. **Gym settings.** `GymSettings` gets `DailyPointCap` and `BookingCancelWindowHours`. The time zone stays `Workspace.TimeZone`, never `GymSettings`. The cap is stored per gym but treated as a constant in V1 (always 300, seeded, not editable). It counts only earned points; points returned from a cancelled shop reservation do not count toward it. Challenge prizes do not count toward it either: the winner gets the full prize, and it is not added to `MemberPoints.EarnedToday` (Ali, 2026-12-24).
5. **Check-in refusals.** `CheckIns.RefusalReason` names now match the API error codes (`LocationDenied`, `TooFar`, `QrInvalid`, `AlreadyToday`).
6. **DMs.** `MemberProfiles.DmsEnabled` is removed because DMs exist only between partners.
7. **From the v4.2 page (2026-12-13).** `MemberSubscriptions.Status` adds `Frozen` (`Active, Frozen, Expired, Cancelled`). Booking statuses are `Requested, Approved, Rejected, Withdrawn, CancelRequested, Cancelled, Attended, NoShow` (old names `CancellationRequested`, `CancelledByStaff`). `Challenges.Metric` is `CheckIns` only in V1; `Points` and `Sessions` are P2. `ShopItems` gets `MaxPerReservation` (default 3), and `ReservationValidHours` defaults to 48. `Conversations.Type` `Direct` is for partners only, and `Messages.ReplyToStoryId` is allowed only if the two are partners.
8. **Point notes and reservation numbers (Ali, 2026-12-17, for P.6L).** `PointTransactions.Note` (nullable, max 200) holds the text staff type for adjustments and check-in corrections; `Reason` keeps its meaning. `ShopReservations.ReservationNumber` counts up per gym, is unique with `WorkspaceId` and is shown as `R-0042`. `GymSettings.NextReservationNumber` (default 1) hands out the next number with one atomic UPDATE per reservation.
9. **Review changes (Yasser and Ali, 2026-12-18).**
   - **Join approval.** With `GymSettings.JoinRequiresApproval` on, `POST /gyms/join` (gym or member code) creates a `Pending` membership; a gym admin or the front desk approves or rejects it, which sets `ApprovedByUserId` and `ApprovedAt`. `WorkspaceMemberships.Status` is the gym's truth and `IsActive` stays the starter's access flag: true only when `Active`, so `Pending`, `Rejected` and `Left` members get no gym content. One `Pending` or `Active` membership per user per gym (partial unique index); a `Rejected` user may ask again.
   - **Referral (deferred to T3, the last week; not in the first build).** The member whose code was used gets the `Referral` rule points (default 100) once, when the new member is approved and makes a first accepted check-in within 30 days of approval (idempotency key = referred membership id). The Recruiter badge uses the same rule. Referral points count toward the daily cap.
   - **Streaks** (week = Monday to Sunday, gym-local). 0 visits breaks the streak, 1 to 2 keep it, 3 or more add 1 (max 1 per week). Visit bonuses in one week: 4th 40 and 5th 75. The 6th (100) and 7th (125) are seeded in PointRules as Visit6 and Visit7 with IsEnabled = false; staff can switch them on later with no code change. The Regular, Iron Habit and Comeback rules count only weeks with 3 or more visits. `MemberPoints.BestStreakWeeks` keeps the best streak ever. `MemberPoints.StreakWeekStart` records the last week already counted, so the weekly update never adds 1 twice for the same week.
   - **Point history.** `PointTransactions.Points` is what was given; `OriginalPoints` keeps the amount before the cap cut it; `Multiplier` shows a double window.
   - **Cap counter.** `MemberPoints.EarnedToday` is updated in one atomic UPDATE (reset when `EarnedTodayDate` is not today's gym-local date, add, check the 300 cap), so two awards at the same moment cannot both pass the cap.
10. **Review decisions (Yasser, 2026-12-19).**
   - **Kept:** join approval and the streak rule (backend only, no new screens). Visit6 and Visit7 are seeded but switched off (IsEnabled = false). Referral points move to T3.
   - **Train together.** `TrainTogetherRequests.SuggestedTime` is one date and time (`timestamptz`), as in the M8 stubs.
   - **Roles (P.4).** Roles are fixed in V1: the starter Admin (level 1) and the seeded gym roles Manager, Coach, Front desk and Member. No custom roles in V1.
   - **`GymPolicies` (P.4).** The table stays (it is built). V1 reads only `AdminsCanManageRoles` (default off, used by the role management guard); the member visibility switches are not used in V1.
   - **`DateOfBirth` (P.4).** The API treats it as a date (`ddMMyyyy`, `DateOnly`). The starter column `Users.DateOfBirth` stays `ddMMyyyy` text, so the starter is not changed.

## Gym discovery (M1.21, 2026-12-28)
Built (M1.21 to M1.23): everything below, with the migrations `AddGymListing`, `AddGymHoursAmenities`, `AddJoinSource` and `AddGymBlocks`.

1. **Listing** is four columns on `GymSettings` (`IsListed`, `City`, `Area`, `ShowPhone`). Address, description, phone and map location are the existing columns; the name and logo stay on `Workspace`.
2. **Opening hours and amenities** are gym-wide: `GymOpeningHours` (up to 3 ranges a day, not derived from `SpaceHours`; a check constraint keeps `ClosesAt` after `OpensAt`; index `(WorkspaceId, DayOfWeek)`) and `GymAmenities` (key `(WorkspaceId, Code)`). The city and amenity lists live in code (`DirectoryCatalog`), not in tables.
3. **Memberships.** `Status` adds `Cancelled` (the person withdrew a pending request; the row stays as history) and the new `JoinSource` column tells a directory request from a code join, for the request limits. Both are stored as text; rows from before the column, and staff adds and invites, read `Code`.
4. **Blocks.** `GymBlocks` has one row per gym and person (key `(WorkspaceId, UserId)`; deleted with the gym or the user). It stops directory requests, code joins and the code preview, not a staff add or an email invite.
5. The public directory reads across gyms, so it uses `ITenantScope.Bypass` with an explicit projection to the public fields.

## SaaS billing (V2, not built)
Gyms are the platform's paying customers. V2 records each gym's subscription (plan, status, paid-until date), see #665. It is separate from the membership plans and dues a gym charges its members (module 2). V1 has no billing, and the Billing tab is a placeholder.

## Still unknown (verify)
- VPS size and domain.
- Whether the frontend CI has a deploy step (I read the workflows but did not run them).
