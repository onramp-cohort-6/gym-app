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

Input from P.6L (#58); Layla reviews the stubs in S0.1. "Existing" routes are already in the API.

- Response lists only what goes in payload. Paging fields are left out: "cursor page" and "offset page" follow the conventions above.
- Errors lists only the specific codes. 401, 403, 403 `Feature.Disabled` and 422 `Validation.Failed` (a missing or invalid field) apply everywhere.
- Key: the route accepts an `Idempotency-Key` header. Besides check-in and shop reservation, points adjustments and coach bookings use it too.
- ? marks an optional field.
- Feature key: named under each heading. No key means the routes are never switched off.
- preferredTimes is always a list of day, from and to, in gym-local time.

### M4 Check-in (F10)

Feature key: `gym.checkIn`, except the QR and join code routes, which have no key.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/check-ins/status` | member | | checkedInToday, checkedInAt, gymLatitude, gymLongitude, radiusMeters | |
| POST | `/check-ins` | member | Key. qrToken, latitude?, longitude? (both empty when location is denied) | id, checkedInAt, localDate, pointsEarned, breakdown[] (label, points), balance, weekVisits, weekTarget, streakWeeks, newBadges[] | 422 `CheckIn.LocationDenied`, 422 `CheckIn.TooFar`, 422 `CheckIn.QrInvalid`, 409 `CheckIn.AlreadyToday` |
| GET | `/me/check-ins` | member | Cursor page | id, checkedInAt, pointsEarned | |
| GET | `/check-ins` | `checkin.manage` | Offset page; from, to, userId?, status?, method? | id, userId, memberName, checkedInAt, localDate, status, refusalReason, method, distanceMeters, correctedByName, correctionReason | |
| POST | `/check-ins/corrections` | `checkin.manage` | userId (from `/gyms/mine/members/lookup`), localDate, reason (max 200) | id, localDate, method (StaffCorrection), pointsEarned | 404 `Member.NotFound`, 409 `CheckIn.AlreadyToday`, 422 `CheckIn.DateInFuture` |
| GET | `/gyms/mine/check-in-qr` | `checkin.manage` | | qrToken, gymName | |
| POST | `/gyms/mine/check-in-qr/rotate` | `checkin.manage` | | qrToken; the old one stops working at once | |
| GET | `/gyms/mine/join-code` | `checkin.manage` | | joinCode, joinCodeActive | |
| POST | `/gyms/mine/join-code/regenerate` | gym admin | | Existing: joinCode, joinCodeActive | 403 `Workspace.NotAdmin`, 422 `Gym.TimeZoneRequired` |

An error carries no payload, so the "already checked in" screen reads the time from `GET /check-ins/status`.

### M4 Points, levels and leaderboards (F11)

Feature key: `gym.checkIn`.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/me/points` | member | | balance, lifetimePoints, level (number, name, minLifetimePoints), nextLevel (same fields, null at the top), pointsToNextLevel, streakWeeks, weekVisits, weekTarget, weekDays[], weekBonuses[] (visits, points), activeDoubleWindow (name, endsAt, multiplier) | |
| GET | `/me/points/transactions` | member | Cursor page; direction? (earned, spent) | id, occurredAt, points, reason, title, detail | |
| GET | `/leaderboards` | member | period (month, all) | periodStart, periodEnd, entries[] (top 10: rank, userId, displayName, avatarUrl, levelName, points), me (rank, points, isHidden) | |
| GET | `/point-rules` | `points.rules.manage` | | items[]: code, points, isEnabled | |
| PUT | `/point-rules/{code}` | `points.rules.manage` | points, isEnabled | The updated rule | 404 `PointRule.NotFound` |
| GET | `/double-points-windows` | `points.rules.manage` | | items[]: id, name, startsAt, endsAt, multiplier | |
| POST | `/double-points-windows` | `points.rules.manage` | name, startsAt, endsAt, multiplier | The new window | 409 `DoublePoints.Overlaps` |
| PUT | `/double-points-windows/{id}` | `points.rules.manage` | Same as create | The updated window | 404 `DoublePoints.NotFound`, 409 `DoublePoints.Overlaps` |
| DELETE | `/double-points-windows/{id}` | `points.rules.manage` | | | 404 `DoublePoints.NotFound` |
| GET | `/gyms/mine/members/{userId}/points` | `points.adjust` | cursor, take | balance, lifetimePoints, levelName, transactions (cursor page) | 404 `Member.NotFound` |
| POST | `/gyms/mine/members/{userId}/points/adjustments` | `points.adjust` | Key. points (plus or minus), reason (max 200, saved as `PointTransactions.Note`) | transactionId, balance | 404 `Member.NotFound`, 409 `Points.InsufficientBalance` |

### M4 Badges (F12)

Feature key: `gym.checkIn`.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/me/badges` | member | | earnedCount, items[] (all 8): code, name, description, iconKey, isEarned, awardedAt, progressCurrent, progressTarget | |

### M6 Gym shop (F13)

Feature key: `gym.shop`.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/shop/categories` | member | | items[]: id, name. `shop.manage` also sees sortOrder, isActive and inactive ones | |
| POST | `/shop/categories` | `shop.manage` | name, sortOrder | The new category | 409 `Shop.CategoryNameTaken` |
| PUT | `/shop/categories/{id}` | `shop.manage` | name, sortOrder, isActive | The updated category | 404 `Shop.CategoryNotFound`, 409 `Shop.CategoryNameTaken` |
| GET | `/shop/items` | member | Offset page; categoryId? | id, categoryId, name, photoUrl, price, pointsPrice, isInStock. `shop.manage` also sees every product field and inactive ones | |
| GET | `/shop/items/{id}` | member | | List fields plus description, availableQuantity, maxPerReservation, reservationValidHours, memberMayCancel | 404 `Shop.ItemNotFound` |
| POST | `/shop/items` | `shop.manage` | categoryId, name, description, mediaAssetId?, price, pointsPrice?, trackStock, stockQuantity?, maxPerReservation, reservationValidHours, memberMayCancel, isActive | The new product, with id and photoUrl | 404 `Shop.CategoryNotFound`, 404 `Media.NotFound` |
| PUT | `/shop/items/{id}` | `shop.manage` | Same as create | The updated product | 404 `Shop.ItemNotFound`, 404 `Shop.CategoryNotFound`, 404 `Media.NotFound` |
| POST | `/shop/reservations` | member | Key. itemId, quantity, payWith (Counter, Points) | id, reservationNumber (shown as R-0042), status, reservedAt, expiresAt, pointsSpent, amountDue, balance | 404 `Shop.ItemNotFound`, 409 `Shop.OutOfStock`, 422 `Shop.QuantityAboveMax`, 409 `Shop.InsufficientPoints`, 422 `Shop.PointsNotAccepted` |
| GET | `/me/shop-reservations` | member | Cursor page; view (active, history) | id, reservationNumber, itemId, itemName, photoUrl, quantity, status, payWith, pointsSpent, amountDue, reservedAt, expiresAt, canCancel | |
| GET | `/shop/reservations` | `shop.fulfil` | Offset page; status? | /me/shop-reservations fields plus userId, memberName, handledByName, collectedAt | |
| POST | `/shop/reservations/{id}/cancel` | member (own) or `shop.fulfil` | | id, status, pointsReturned, balance (own only) | 404 `Shop.ReservationNotFound`, 409 `Shop.CancelNotAllowed` (members only), 409 `Shop.ReservationNotOpen` |
| POST | `/shop/reservations/{id}/fulfil` | `shop.fulfil` | | id, status (Collected), collectedAt | 404 `Shop.ReservationNotFound`, 409 `Shop.ReservationNotOpen` |

Products and categories are switched off with isActive, never deleted, because old reservations point to them.

### M10 Notifications (F07)

Feature key: `notifications.inbox` for the inbox, `notifications.compose` for send, `notifications.sent` for sent; none for push devices.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/notifications` | member | page, pageSize, filter (All, Unread, Archived), type? | Existing. Adds entityType and entityId, so a tap opens the right screen | |
| GET | `/notifications/unread-count` | member | | Existing | |
| PUT | `/notifications/{id}/read` | member | | Existing | |
| PUT | `/notifications/read-all` | member | | Existing | |
| POST | `/notifications/send` | `notifications.manage` | title, body, type, channels, targeting, link?, expiresAt? | Existing: the new id. Staff already reach only their own gym | 403 `Notifications.OutOfScope` |
| GET | `/notifications/sent` | `notifications.manage` | page, pageSize | Existing | |
| POST | `/account/push-devices` | member | token, platform, name? | Existing | 409 `PushDevice.TokenInUse` |
| DELETE | `/account/push-devices/{deviceId}` | member | | Existing | 404 `PushDevice.NotFound` |

The push and in-app switches belong to the profile settings (F03, #171).

### M1 Staff shortcuts and member profile (F05, F03)

Feature key: none.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/staff/shortcuts` | `bookings.manage`, `shop.fulfil` or `checkin.manage` | | pendingBookings, openReservations, todaysCheckIns (counts; null without that permission) | |
| GET | `/gyms/mine/members/{userId}/profile` | member | | userId, displayName, avatarUrl, bio, goals, experienceLevel, preferredTimes, lookingForPartner, level, badges[], isPartner, conversationId (partners only) | 404 `Member.NotFound` |

### M8 Train together (F23)

Feature key: `gym.trainTogether`.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/partners/search` | member | Cursor page; search?, goal?, level?, time? | userId, displayName, avatarUrl, goals, experienceLevel, preferredTimes, requestState (None, Sent, Received, Waiting), canRequestFrom | |
| POST | `/partner-requests` | member | targetUserId, suggestedTime? (empty means own times), message? | id, status, expiresAt | 404 `Member.NotFound`, 409 `Partner.RequestPending`, 409 `Partner.DeclineWaitActive`, 409 `Partner.AlreadyPartners`, 409 `Partner.NotLooking`, 422 `Partner.SelfRequest` |
| GET | `/partner-requests` | member | Cursor page; direction (incoming, outgoing) | id, userId, displayName, avatarUrl, message, suggestedTime, status, createdAt, expiresAt, canRequestFrom | |
| POST | `/partner-requests/{id}/accept` | receiver | | partnershipId, conversationId | 404 `Partner.RequestNotFound`, 409 `Partner.RequestNotPending` |
| POST | `/partner-requests/{id}/decline` | receiver | | id, status | 404 `Partner.RequestNotFound`, 409 `Partner.RequestNotPending` |
| POST | `/partner-requests/{id}/cancel` | sender | | id, status | 404 `Partner.RequestNotFound`, 409 `Partner.RequestNotPending` |
| GET | `/me/partnerships` | member | | items[]: id, partner (userId, displayName, avatarUrl), status, startedAt, endedAt, conversationId | |
| POST | `/partnerships/{id}/end` | either partner | | id, status, endedAt | 404 `Partner.PartnershipNotFound`, 409 `Partner.AlreadyEnded` |

A member can have several active partnerships.

### M8 Direct chat (F23)

Feature key: `gym.chat`.

Proposed as one set of routes shared with the General channel (Yasser, #192). The chats list is Yasser's (#193).

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/conversations/{id}` | participant | | id, type, partner, isReadOnly, isMuted, partnerLastReadAt (for seen ticks) | 404 `Conversation.NotFound` |
| GET | `/conversations/{id}/messages` | participant | Cursor page | id, senderUserId, body (empty when deleted), status, sentAt, replyToStory | 404 `Conversation.NotFound` |
| POST | `/conversations/{id}/messages` | participant | body (max 2000 characters), replyToStoryId? (partners only) | The new message | 404 `Conversation.NotFound`, 409 `Conversation.ReadOnly` |
| DELETE | `/conversations/{id}/messages/{messageId}` | sender | | Soft delete | 404 `Message.NotFound` |
| PUT | `/conversations/{id}/read` | participant | | lastReadAt | 404 `Conversation.NotFound` |
| PUT, DELETE | `/conversations/{id}/mute` | participant | | Idempotent; PUT mutes, DELETE unmutes | 404 `Conversation.NotFound` |

### M11 Buddy suggestions (F25)

Feature key: `gym.ai.buddyMatching`.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/buddy-suggestions` | member | | items[]: id, userId, displayName, avatarUrl, goals, experienceLevel, preferredTimes, explanation, sharedFactors[] | |
| POST | `/buddy-suggestions/{id}/dismiss` | member | | | 404 `Buddy.NotFound` |

"Send request" on a suggestion uses `POST /partner-requests`.

### M11 AI coach and AI usage (F17, F26), P2

Feature key: `gym.ai.coach` for the coach; none for AI usage.

P2, so S0.1 can leave these out.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | `/coach/plans` | member | goal, experienceLevel, preferredTimes, notes? | id, status, goal, summary, disclaimer, items[] (id, title, note, serviceId, sessionId, startsAt, coachName, price, requiresApproval) | 422 `Coach.NoMatchingSessions` |
| GET | `/coach/plans/{id}` | member (own) | | Same as create | 404 `Coach.PlanNotFound` |
| POST | `/coach/plans/{id}/accept` | member (own) | | id, status | 404 `Coach.PlanNotFound`, 409 `Coach.PlanNotDraft` |
| POST | `/coach/plans/{id}/decline` | member (own) | | id, status | 404 `Coach.PlanNotFound`, 409 `Coach.PlanNotDraft` |
| POST | `/coach/plans/{id}/bookings` | member (own) | Key. itemIds[] | results[]: itemId, bookingId, bookingStatus, errorCode | 404 `Coach.PlanNotFound`, 409 `Coach.PlanNotAccepted` |
| GET | `/ai-usage` | gym admin | from, to | totals, items[]: date, feature, requests, promptTokens, completionTokens, costUsd | 403 `Workspace.NotAdmin` |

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
