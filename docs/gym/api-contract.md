# API contract - Gym Community Platform

Status: P.6A skeleton (2026-12-17). Ali owns this file (F19) and its follow-up items: S0.1 stub controllers (#63) and S0.2 stubs behind `Stubs:Enabled` (#64). Yasser and Layla list their routes in P.6Y (#57) and P.6L (#58); Ali adds them to their sections below in S0.1, and they review their parts. The machine-readable contract is the generated `/openapi/v1.json`; this file is the human-readable list and the conventions every route follows.

## Conventions

- **Base path** `/api/v1`. JSON, camelCase. Bearer token on every route unless marked public.
- **Session gym.** Gym routes act on the session gym (the `workspace_id` claim, through `CallerContextService`). No gym id in the URL. Plain resource names: `/posts`, `/challenges`, `/membership-plans`. Staff and member routes are told apart by permission, not by a URL prefix.
- **Envelope** (existing `BaseResponse`): `{ status, message, code, errors, payload }`. `code` is the error code, null on success; `errors` holds field errors on 422.
- **Cursor page** (streams: feed, reels, comments, replies, standings, story viewers): query `?cursor=&take=`, `take` default 20, max 50. Payload `{ items, nextCursor }`; `nextCursor` is opaque (encoded `createdAt` + `id`) and null on the last page.
- **Offset page** (staff tables, the starter's Phase 19 convention): query `?page=&pageSize=&search=`, `pageSize` default 50, max 100. Payload `{ items, page, pageSize, totalCount, totalPages }`.
- **Error codes** `Module.Reason` (S0.10), for example `Post.MediaNotReady`, `Comment.ReplyTooDeep`, `Challenge.NotActive`, `Subscription.NotActive`. HTTP status: 422 validation, 404 not found, 409 conflict, 403 forbidden. An id from another gym is always 404, never 403.
- **Feature switches.** A route whose feature key is off answers 403 `Feature.Disabled`. A key covers only the routes listed for it, never a whole tag.
- **Idempotent toggles.** Likes and challenge participation use PUT to set and DELETE to clear. Repeating either changes nothing.
- **Idempotency-Key** (S0.11, #149): POST check-in, booking request, shop reservation and record payment (`POST /payments`) accept an `Idempotency-Key` header (a client-made UUID). A repeat with the same key returns the first result and changes nothing.
- **Times.** Timestamps are UTC, serialized `ddMMyyyy HH:mm:ss` (the starter's converter).
- **Date-only values** (`startsOn`, `expiresOn`, `dueOn`) are gym-local dates serialized `ddMMyyyy`, e.g. `17122026`, the same pattern as `User.DateOfBirth`. S0.1 adds a `DateOnly` converter next to `DateTimeOffsetFormatConverter`.
- **Enums.** Gym enums (statuses, types, kinds) are sent as their names, e.g. `Active`, `Reel`, with a per-enum `JsonStringEnumConverter` attribute. Starter enums keep numbers, so the existing client does not break.
- **Money.** Decimal, 2 places; the currency comes from the gym settings.
- **Media.** A post, challenge cover or knowledge PDF references a `mediaAssetId` from `POST /media/uploads`. The server shows it only once the asset is `Ready`.
- **Stubs** (S0.1, S0.2). Each stub returns the real envelope with sample data matching the Stitch text. With `Stubs:Enabled` off, a stub answers 501.

## Module tags

| Tag | Feature key | Owner |
|---|---|---|
| M1 Identity and gyms | (none) | Yasser, Ali (gym admin) |
| M2 Memberships and accounting | `gym.accounting` | Ali |
| M3 Services and booking | `gym.services` | Yasser |
| M4 Check-in, points, badges, leaderboards | `gym.checkIn` | Layla |
| M5 Challenges | `gym.challenges` | Ali |
| M6 Gym shop | `gym.shop` | Layla |
| M7 Social feed | `gym.social` | Ali |
| M8 Chat and train together | `gym.chat`, `gym.trainTogether` | Yasser, Layla |
| M9 Reports and moderation | `gym.reports` | Yasser |
| M10 Notifications and Comeback | `notifications.inbox` (inbox routes), `gym.comeback` (Comeback routes only) | Layla, Yasser |
| M11 AI | `gym.ai.assistant`, `gym.ai.buddyMatching`, `gym.ai.coach` | Ali, Yasser, Layla |
| Platform | (starter keys) | starter |

## Ali's routes (P.6A)

"Existing" routes are already in the API. "Member" means any active member of the session gym.

### M1 Gym administration (F04)

| Method | Route | Who | Notes |
|---|---|---|---|
| GET | `/workspaces/mine/settings` | gym admin | Existing: name, display name, logo, time zone, currency |
| PUT | `/workspaces/mine/settings` | gym admin | Existing |
| POST, DELETE | `/workspaces/mine/logo` | gym admin | Existing |
| GET | `/gyms/mine/settings` | gym admin | `GymSettings`: address, phone, description, latitude, longitude, check-in radius, booking cancel window, partner request expiry, decline wait |
| PUT | `/gyms/mine/settings` | gym admin | Same fields; radius 25 to 1000 m (422 `GymSettings.RadiusOutOfRange`) |
| POST | `/gyms/mine/join-code/regenerate` | gym admin | Existing |
| GET | `/gyms/mine/members` | `users.read` | Offset page; `search`, `status` (active, left), `role`. Row: name, avatar, role, points, last visit, subscription status |
| GET | `/gyms/mine/members/{userId}` | `users.read` | Profile, points, level, last visit, current subscription, open dues |
| GET | `/gyms/mine/members/lookup` | `users.read`, `checkin.manage` or `payments.record` | `search` (min 2 chars), max 20 results. Returns only id, name, photo and member number, so Front desk can find a member without `users.read` |
| GET | `/gyms/mine/dashboard` | `dashboard.access` | Tiles: members today, check-ins, bookings, overdue dues, open reports, comeback results |

`DailyPointCap` is stored on `GymSettings` (default 300 points per member per gym-local day, ER v4.2) but is treated as a constant in V1: it is not in GET/PUT `/gyms/mine/settings` and no route changes it. A later version may make it editable.

Staff invites, roles and per-gym feature switches use the existing workspace member, invite, role and `/platform/workspaces/{id}/features` routes.

### M2 Memberships and accounting (F14)

| Method | Route | Who | Notes |
|---|---|---|---|
| GET | `/membership-plans` | member | Active plans; `memberships.manage` also sees archived ones |
| POST | `/membership-plans` | `memberships.manage` | Name, description, duration days, price, sort order |
| PUT | `/membership-plans/{id}` | `memberships.manage` | Price changes never touch sold subscriptions |
| POST | `/membership-plans/{id}/archive` | `memberships.manage` | Sets `IsActive` false; no delete |
| GET | `/subscriptions` | `memberships.manage` | Offset page; `userId`, `status` (`Active`, `Frozen`, `Expired`, `Cancelled`) |
| POST | `/subscriptions` | `memberships.manage` | Assign: user, plan, start date, discount. Creates the due |
| POST | `/subscriptions/{id}/freeze` | `memberships.manage` | 409 `Subscription.NotActive` |
| POST | `/subscriptions/{id}/unfreeze` | `memberships.manage` | Moves the end date by the frozen days |
| POST | `/subscriptions/{id}/cancel` | `memberships.manage` | |
| POST | `/subscriptions/{id}/renew` | `memberships.manage` | New subscription with `RenewedFromId` |
| GET | `/dues` | `memberships.manage` | Offset page; `status` (`Open`, `Paid`, `Overdue`, `Waived`), `userId` |
| POST | `/dues/{id}/waive` | `memberships.manage` | Reason required |
| POST | `/payments` | `payments.record` | Amount, method, kind, due ids; closes the dues it pays, returns the receipt number. `Idempotency-Key` header |
| GET | `/payments` | `payments.record` | Offset page; `userId`, date range |
| GET | `/payments/{id}/receipt` | `payments.record` or the paying member | Printable receipt data, numbered per gym |
| GET | `/me/membership` | member | Current plan, end date, open dues, recent receipts |

### M5 Challenges (F15)

| Method | Route | Who | Notes |
|---|---|---|---|
| GET | `/challenges` | member | `status` (`Active`, `Ended`; `Draft` for staff); joined flag per row |
| GET | `/challenges/{id}` | member | Dates, description, top-3 rewards, my score and rank |
| PUT | `/challenges/{id}/participation` | member | Join; idempotent. 409 `Challenge.NotActive` |
| DELETE | `/challenges/{id}/participation` | member | Leave while active |
| GET | `/challenges/{id}/standings` | member | Cursor page; check-in count and rank; members with `ShowOnLeaderboard` off are hidden |
| POST | `/challenges` | `challenges.manage` | Title, description, dates, cover `mediaAssetId`, rewards for ranks 1 to 3 (bonus over 30). Metric fixed to `CheckIns` |
| PUT | `/challenges/{id}` | `challenges.manage` | Dates and rewards locked once `Active` |
| POST | `/challenges/{id}/publish` | `challenges.manage` | `Draft` to `Active` |
| DELETE | `/challenges/{id}` | `challenges.manage` | `Draft` only |

### M7 Social feed (F21)

| Method | Route | Who | Notes |
|---|---|---|---|
| GET | `/feed` | member | Cursor page of Posts and Reels, newest first, only `Published` with `Ready` media |
| GET | `/reels` | member | Cursor page of Reels |
| GET | `/stories` | member | Active stories grouped by author, unseen first |
| POST | `/posts` | member | `type` (`Post`, `Reel`, `Story`), `caption`, `mediaAssetId`. `Pending` until media is `Ready` |
| GET | `/posts/{id}` | member | Post with my like flag |
| DELETE | `/posts/{id}` | author | Soft delete |
| PUT, DELETE | `/posts/{id}/like` | member | Idempotent; 409 `Post.StoryNotLikeable` on stories |
| GET | `/posts/{id}/comments` | member | Cursor page of top-level comments |
| POST | `/posts/{id}/comments` | member | Body, optional `parentCommentId`; 422 `Comment.ReplyTooDeep` on a reply to a reply |
| GET | `/comments/{id}/replies` | member | Cursor page |
| DELETE | `/comments/{id}` | author | Soft delete |
| PUT, DELETE | `/comments/{id}/like` | member | Idempotent |
| POST | `/stories/{id}/views` | member | Idempotent; the owner's own view is not counted |
| GET | `/stories/{id}/viewers` | story author | Cursor page |
| GET | `/moderation/content` | `moderation.manage` | Offset page; `type` (`Post`, `Reel`, `Story`, `Comment`), `status` |
| POST | `/moderation/posts/{id}/hide`, `/moderation/posts/{id}/restore` | `moderation.manage` | Reason; hidden content leaves the app at once |
| POST | `/moderation/comments/{id}/hide`, `/moderation/comments/{id}/restore` | `moderation.manage` | Same |

Story replies go through the DM route (P.6L) with a `replyToStoryId` field, partners only.

### Media (F20)

| Method | Route | Who | Notes |
|---|---|---|---|
| POST | `/media/uploads` | member | Existing. Adds kind `Video` and `durationSeconds` (max 60; 422 `Media.VideoTooLong`); reels and stories 1080x1920 |
| POST | `/media/{id}/uploaded` | owner | Existing |
| GET | `/media/{id}` | owner | Existing; `Processing` and `Ready` once the worker lands |

### M11 Knowledge base (F27)

New permission `knowledge.manage`, added to `PermissionCatalog` with the M11 schema item (#153).

| Method | Route | Who | Notes |
|---|---|---|---|
| GET | `/knowledge/documents` | `knowledge.manage` | Offset page; title, source type, language, `status` (`Draft`, `Indexing`, `Indexed`, `Failed`), indexed at |
| POST | `/knowledge/documents` | `knowledge.manage` | Text (`title`, `content`, `language`) or PDF (`mediaAssetId`) |
| GET | `/knowledge/documents/{id}` | `knowledge.manage` | With chunk count |
| PUT | `/knowledge/documents/{id}` | `knowledge.manage` | Re-indexes only when the content hash changes |
| DELETE | `/knowledge/documents/{id}` | `knowledge.manage` | Removes its chunks |
| POST | `/knowledge/documents/{id}/reindex` | `knowledge.manage` | 202; status goes to `Indexing` |
| POST | `/knowledge/search` | `knowledge.manage` | Test search: query in, ranked chunks with scores out; this gym's chunks only |

## Yasser's routes (P.6Y)

From P.6Y (#57). Ali adds them in S0.1; Yasser reviews.

## Layla's routes (P.6L)

From P.6L (#58). Ali adds them in S0.1; Layla reviews.

## SignalR events

All events use the existing `NotificationHub` at `/api/v1/hubs/notifications`. On connect the user joins `user_{userId}` and, once gym events exist, `gym_{workspaceId}` for the session gym. Events are hints: the app re-reads through the API, which stays the source of truth.

| Event | Group | Payload | Purpose |
|---|---|---|---|
| `notification.new` | `user_{id}` | existing | In-app notification |
| `notification.deleted` | `user_{id}` | existing | |
| `post.created` | `gym_{workspaceId}` | `{ postId, type, authorUserId }` | "New posts" pill; sent when the post becomes `Published` |
| `post.hidden` | `gym_{workspaceId}` | `{ postId }` | Removes hidden or deleted content from open screens |
| `media.ready` | `user_{id}` | `{ mediaAssetId, status, failureReason }` | Tells the uploader the post is live, or why it failed |
| `comment.created` | `gym_{workspaceId}` | `{ postId, commentId, parentCommentId }` | Live comment count and thread refresh |

Chat events (`message.created`, seen ticks) are added with M8 by their owners.
