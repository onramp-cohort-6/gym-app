# API contract - Gym Community Platform

Status: P.6A skeleton (2026-12-17). Ali owns this file (F19) and its follow-up items: S0.1 stub controllers (#63) and S0.2 stubs behind `Stubs:Enabled` (#64). Yasser and Layla list their routes in P.6Y (#57) and P.6L (#58); Ali adds them to their sections below in S0.1, and they review their parts. The machine-readable contract is the generated `/openapi/v1.json`; this file is the human-readable list and the conventions every route follows.

## Conventions

- **Base path** `/api/v1`. JSON, camelCase. Bearer token on every route unless marked public.
- **Session gym.** Gym routes act on the session gym (the `workspace_id` claim, through `CallerContextService`). No gym id in the URL. Plain resource names: `/posts`, `/challenges`, `/membership-plans`. Staff and member routes are told apart by permission, not by a URL prefix.
- **Envelope** (existing `BaseResponse`): `{ status, message, code, errors, payload }`. `code` is the error code, null on success; `errors` holds field errors on 422.
- **Cursor page** (streams: feed, reels, comments, replies, standings, story viewers): query `?cursor=&take=`, `take` default 20, max 50. Payload `{ items, nextCursor }`; `nextCursor` is opaque (encoded `createdAt` + `id`) and null on the last page.
- **Offset page** (staff tables, the starter's Phase 19 convention): query `?page=&pageSize=&search=`, `pageSize` default 50, max 100. Payload `{ items, page, pageSize, totalCount, totalPages }`.
- **Error codes** [`Module.Reason` (S0.10)](error-codes.md), for example `Post.MediaNotReady`, `Comment.ReplyTooDeep`, `Challenge.NotActive`, `Subscription.NotActive`. HTTP status: 422 validation, 404 not found, 409 conflict, 403 forbidden, 429 rate limit or budget used up (`Assistant.RateLimited`, `Assistant.BudgetExceeded`), 503 provider unavailable (`Assistant.Unavailable`). An id from another gym is always 404, never 403.
- **Feature switches.** A route whose feature key is off answers 403 `Feature.Disabled`. A key covers only the routes listed for it, never a whole tag.
- **Idempotent toggles.** Likes and challenge participation use PUT to set and DELETE to clear. Repeating either changes nothing.
- **Idempotency-Key** (S0.11, #149): POST check-in, booking request, shop reservation, record payment (`POST /payments`) and points adjustment accept an `Idempotency-Key` header (a client-made UUID; another value is 422 `Idempotency.KeyInvalid`). A repeat with the same key, user, gym, route and request returns the first 2xx answer unchanged, with the response header `Idempotent-Replayed: true`, and changes nothing. The same key with another body or target is 409 `Idempotency.KeyReused`; the same key while the first request still runs is 409 `Idempotency.InProgress` (retry shortly). Only a 2xx answer is remembered: after any other answer the key is free, so a client fixes the request and retries with the same key. A key is remembered 24 hours. Without the header the request just runs.
- **Times.** Timestamps are UTC, serialized `ddMMyyyy HH:mm:ss` (the starter's converter).
- **Gym-local helpers** (M3.10-B, #175). `GymTime` (`Core.Application/Common/GymTime`) is the one place that converts between UTC instants and the gym wall clock (`Workspace.TimeZone`): `ToUtc`, `ToLocal`, `Today`, `StartOfWeek` (Monday), `LocalDayRangeUtc`. A local time that does not exist on the spring-forward night is 422 `Gym.LocalTimeDoesNotExist` for user input; `ToUtcLenient` moves it to the first valid instant for jobs. An ambiguous time takes the first occurrence. 422 `Gym.TimeZoneRequired` / `Gym.TimeZoneInvalid` when the gym has no usable zone.
- **Time-of-day values** (opening hours, session start, coach hours, preferred times) are gym-local `HH:mm` strings, e.g. `07:30` (`TimeOnly` with `TimeOnlyFormatConverter`; schema pattern `^([01]\d|2[0-3]):[0-5]\d$`).
- **Date-only values** (`startsOn`, `expiresOn`, `dueOn`) are gym-local dates serialized `ddMMyyyy`, e.g. `17122026`, the same pattern as `User.DateOfBirth`. `DateOnlyFormatConverter` sits next to `DateTimeOffsetFormatConverter` (schema pattern `^\d{8}$`); query-string dates use the same format.
- **Enums.** Gym enums (statuses, types, kinds) are sent as their names, e.g. `Active`, `Reel`, with a per-enum `JsonStringEnumConverter` attribute. Starter enums keep numbers, so the existing client does not break.
- **Money.** Decimal, 2 places; the currency comes from the gym settings.
- **Media.** A post, challenge cover or knowledge PDF references a `mediaAssetId` from `POST /media/uploads`. The server shows it only once the asset is `Ready`.
- **OpenAPI document** (`/openapi/v1.json`) is OpenAPI 3.1, the version the client generators read. It has no `servers` list: every path starts with `/api/v1`, and each client sets its own base URL (the origin only). Starter routes the member app calls declare their 200 envelope so the generated clients are typed (`GET /account/profile`, `POST /users/me/change-password`, `GET /account/sessions`, `DELETE /account/sessions/{sessionId}`, `GET /auth/my-workspaces`); `POST /auth/switch-workspace` does not, because native and web clients get different bodies (the sign-in item settles it). Every operation has an `operationId` `Controller_Action` (a stub controller's `Stubs` suffix dropped, e.g. `MyPoints_GetPoints`); the generated client methods are named after it, so a real controller that replaces a stub keeps the stub's controller name (without `Stubs`) and its action names. Numbers are described as `integer` or `number` only (the server still reads a number sent as a string). An enum schema never lists `null` among its values; a nullable enum property says so itself (`oneOf` with a `null` type). A timestamp in a JSON body is a string with the pattern `^\d{8} \d{2}:\d{2}:\d{2}$` (`ddMMyyyy HH:mm:ss`, UTC) and no `format`; a timestamp in a query string (`from`/`to` on the starter's activity and jobs routes) stays `format: date-time`, because the query binder reads ISO 8601.
- **Stubs** (S0.1, S0.2). Each stub returns the real envelope with sample data matching the Stitch text. With `Stubs:Enabled` off, a stub answers 501 `Stub.Disabled`. In `/openapi/v1.json` a stub operation carries `x-stub: true` and its route-specific codes in `x-error-codes`.

## Module tags

| Tag | Feature key | Owner |
|---|---|---|
| M1 Identity and gyms | (none) | Yasser, Ali (gym admin) |
| M2 Memberships and accounting | `gym.memberships` (plans and subscriptions), `gym.accounting` (dues, payments, receipts) | Ali |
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

A gym is a Managed workspace (V1: only the platform admin creates one). In a Personal workspace a role grants no gym
permission (the platform admin keeps theirs). Routes that check the kind themselves through `GymAdminGuard` answer 403
`Gym.NotAGym`; today that is `POST /gyms/mine/join-code/regenerate`, `GET /gyms/mine/settings` and `PUT /gyms/mine/settings`. Routes behind a starter permission or
`WorkspaceAdminGuard` (for example `/workspaces/mine/settings`) do not check the kind yet.

### M1 Gym administration (F04)

| Method | Route | Who | Notes |
|---|---|---|---|
| GET | `/workspaces/mine/settings` | gym admin | Existing: name, display name, logo, time zone, currency |
| PUT | `/workspaces/mine/settings` | gym admin | Existing |
| POST, DELETE | `/workspaces/mine/logo` | gym admin | Existing |
| GET | `/gyms/mine/settings` | gym admin | `GymSettings`: address, phone, description, latitude, longitude, check-in radius, booking cancel window, partner request expiry, decline wait, joinRequiresApproval (ER v4.2) |
| PUT | `/gyms/mine/settings` | gym admin | Same fields; every field required: a missing `joinRequiresApproval` is a 422 `Validation.Failed` and changes nothing (never read as false); radius 25 to 1000 m (422 `GymSettings.RadiusOutOfRange`); booking cancel window 0 to 168 h, partner request expiry 1 to 30 days, decline wait 0 to 90 days |
| POST | `/gyms/mine/join-code/regenerate` | gym admin | Existing |
| GET | `/gyms/mine/members` | `users.read` | Offset page; `search`, `status` (Pending, Active, Rejected, Left; ER v4.2 `WorkspaceMemberships.Status`), `role`. Row: name, avatar, role, points, last visit, subscription status. Default `status` is Active; `search` matches name, username and member number; ordered by name. Subscription status stays null until the membership tables (M2) exist; last visit is the newest accepted check-in. 403 `Gym.NotAGym` in a Personal workspace |
| GET | `/gyms/mine/members/{userId}` | `users.read` | Profile, points, level, last visit, current subscription, open dues (subscription null and dues empty until the membership tables (M2) exist; afterwards the subscription follows `gym.memberships` and the dues `gym.accounting`). Any status; a user with no membership in this gym is 404 `Member.NotFound`; 403 `Gym.NotAGym` in a Personal workspace |
| GET | `/gyms/mine/members/lookup` | `users.read`, `checkin.manage` or `payments.record` | `search` (min 2 chars, else 422 `Validation.Failed`; wildcards are literal), max 20 results, Active members of this gym only, ordered by name. Returns only id, name, photo and member number, so Front desk can find a member without `users.read`. A person with none of the three permissions gets 403 |
| GET | `/gyms/mine/join-requests` | `checkin.manage` | Join approval (ER v4.2, built in M1.17-C): with `GymSettings.JoinRequiresApproval` on, a join waits here. Offset page; `status` (Pending, Rejected; default Pending). Row: userId, displayName, avatarUrl, requestedAt, status, referredByName? (the member whose invite code was used), decidedAt?, decidedByName?, isBlocked (see "M1 Gym discovery"). Its own route with `checkin.manage` (Admin, Manager, Front desk), because Front desk has no `users.read` for the members list 422 `JoinRequests.StatusInvalid` when `status` is Active or Left |
| POST | `/gyms/mine/members/{userId}/approve` | `checkin.manage` | Approves a Pending join: status Active, sets `ApprovedByUserId` and `ApprovedAt`. Returns userId, status, decidedAt. 404 `Member.NotFound`, 409 `Member.NotPending` |
| POST | `/gyms/mine/members/{userId}/reject` | `checkin.manage` | reason? (max 200). Rejects a Pending join: status Rejected, sets `ApprovedByUserId` and `ApprovedAt`. The reason goes only into the member's notification; it is not stored (no ER column). A rejected user may ask again. Returns userId, status, decidedAt. 404 `Member.NotFound`, 409 `Member.NotPending` |
| POST | `/gyms/mine/members/{userId}/remove` | `checkin.manage` | Body `{ hideContent? }` (default false; true also sets `ContentHiddenAt` once). Ends an Active membership: status Left, `LeftAt` set, access ends on the next request, the person leaves the gym's chat group. Returns userId, status, leftAt. Who may: a role with a higher level number than the person, an Admin for another Admin, the platform admin; never yourself (403 `Member.CannotRemove`). 404 `Member.NotFound` (also another gym's person), 409 `Member.NotActive` (Pending, Rejected, Left), 409 `Workspace.SoleAdmin` (the last Admin), 409 `Coach.HasFutureSessions` (the person coaches a Scheduled session that has not started; sessions only, availability and time off do not count), 409 `Member.RemoveBusy` (their bookings kept changing; try again). Future bookings in the same transaction: Requested becomes Rejected, Approved, CancelRequested and an early Attended (marked by check-in before the start) become Cancelled; past bookings do not change; the places are free again. Shop reservations, points and check-ins are not changed. The person can join again with the code: a new row, the Left row stays as history. Sends the `member.removed` webhook. Known limit: a person whose only workspace is this gym cannot sign in afterwards, so cannot join again with the code |
| GET | `/gyms/mine/dashboard` | `dashboard.access` | Tiles: members today, check-ins, bookings, overdue dues, open reports, comeback results |

`DailyPointCap` is stored on `GymSettings` (default 300 points per member per gym-local day, ER v4.2) but is treated as a constant in V1: it is not in GET/PUT `/gyms/mine/settings` and no route changes it. A later version may make it editable.

Staff invites, roles and per-gym feature switches use the existing workspace member, invite, role and `/platform/workspaces/{id}/features` routes.

### M2 Memberships and accounting (F14)

Feature keys: `gym.memberships` for the plan and subscription routes and the plan part of `/me/membership`; `gym.accounting` for dues, payments and receipts. Decided on #432 (2026-12-30), so a gym can use plans before it records money.

- Both keys start off until the module 2 tables ship in V2 (`gym.accounting` through the `TurnAccountingOffByDefault` migration). A platform admin can turn `gym.memberships` on alone.
- **The due is optional.** Assigning or renewing a subscription creates its due only while `gym.accounting` is on. Otherwise no due is written and `SubscriptionCreatedDto.due` is null. Turning `gym.accounting` on later does not create dues for subscriptions sold before.

| Method | Route | Who | Notes |
|---|---|---|---|
| GET | `/membership-plans` | member | Active plans; `memberships.manage` also sees archived ones |
| POST | `/membership-plans` | `memberships.manage` | Name, description, duration days, price, sort order |
| PUT | `/membership-plans/{id}` | `memberships.manage` | Price changes never touch sold subscriptions |
| POST | `/membership-plans/{id}/archive` | `memberships.manage` | Sets `IsActive` false; no delete |
| GET | `/subscriptions` | `memberships.manage` | Offset page; `userId`, `status` (`Active`, `Frozen`, `Expired`, `Cancelled`) |
| POST | `/subscriptions` | `memberships.manage` | Assign: user, plan, start date, discount. Creates the due while `gym.accounting` is on; `due` is null otherwise |
| POST | `/subscriptions/{id}/freeze` | `memberships.manage` | 409 `Subscription.NotActive` |
| POST | `/subscriptions/{id}/unfreeze` | `memberships.manage` | Moves the end date by the frozen days |
| POST | `/subscriptions/{id}/cancel` | `memberships.manage` | |
| POST | `/subscriptions/{id}/renew` | `memberships.manage` | New subscription with `RenewedFromId`. Its due follows the same rule as assigning |
| GET | `/dues` | `memberships.manage` | Offset page; `status` (`Open`, `Paid`, `Overdue`, `Waived`), `userId` |
| POST | `/dues/{id}/waive` | `memberships.manage` | Reason required |
| POST | `/payments` | `payments.record` | Amount, method, kind, due ids; closes the dues it pays, returns the receipt number. `Idempotency-Key` header |
| GET | `/payments` | `payments.record` | Offset page; `userId`, date range |
| GET | `/payments/{id}/receipt` | `payments.record` or the paying member | Printable receipt data, numbered per gym |
| GET | `/me/membership` | member | `gym.memberships`: current plan, end date. Open dues and recent receipts are empty while `gym.accounting` is off |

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
| GET | `/feed` | member | Cursor page of Posts and Reels, newest first, only `Published` with `Ready` media; not the posts a member made during a stay whose gym content is hidden (posts from another stay, such as after a re-join, show) |
| GET | `/reels` | member | Cursor page of Reels, newest first; same visibility rules as `/feed` |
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
| GET | `/stories/{id}/viewers` | story author | Cursor page; 403 `Post.NotAuthor` for anyone else |
| GET | `/moderation/content` | `moderation.manage` | Offset page, newest first; `type` (`Post`, `Reel`, `Story`, `Comment`), `status` (`Published`, `Hidden`, `Deleted`, which includes expired stories). `preview` is cut at 120 characters; `hiddenReason` is the staff reason, else null |
| POST | `/moderation/posts/{id}/hide`, `/moderation/posts/{id}/restore` | `moderation.manage` | Reason; hidden content leaves the app at once |
| POST | `/moderation/comments/{id}/hide`, `/moderation/comments/{id}/restore` | `moderation.manage` | Same |

A post (feed, reels, `GET /posts/{id}`, `POST /posts`) carries `mediaWidth` and `mediaHeight`: the pixels of the file behind `mediaUrl` (`MediaAssets.Width` and `Height`), integers, null when `mediaUrl` is null. The app reserves the space before the image loads. Display rule: photos are cropped at upload to 1:1 or 3:4 and shown uncropped, full width, in the feed.

**Reels and single posts (M7.3-B, #239).** `POST /posts` with `type` `Reel` takes a video asset of the caller's own (an image is 404 `Media.NotFound`); it may still be processing, and the answer is then `Pending`. `GET /posts/{id}` returns a post, reel or live story that members can see. Its author also reads it while the media is not `Ready` (`status` `Pending`, `mediaUrl` null). Another gym's, a deleted, hidden or expired post, and someone else's unready one, are 404 `Post.NotFound`. `DELETE /posts/{id}` is a soft delete by the author: 403 `Post.NotAuthor` for a post the caller can see, else 404 `Post.NotFound` (also for a repeat).

**Comments (M7.6-B, #189).** `GET /posts/{id}/comments` and `GET /comments/{id}/replies` are cursor pages, newest first, of Published comments; comments written during a stay whose gym content is hidden are left out (same rule as the feed). `POST /posts/{id}/comments` trims the body (1 to 1000 characters, else 422) and answers the new `CommentDto`; `parentCommentId` must be a published top-level comment of the same post (404 `Comment.NotFound` otherwise, 422 `Comment.ReplyTooDeep` for a reply). A post that members cannot see (another gym, hidden, deleted, media not Ready) and every story is 404 `Post.NotFound`. `DELETE /comments/{id}` is the author's only (403 `Comment.NotAuthor`, 404 `Comment.NotFound` also for a repeat); a deleted top-level comment takes its replies with it. Deleting a reply whose top-level comment was already deleted changes no count. `commentCount` of a post counts comments and replies; `replyCount` of a comment counts its published replies. A comment sends the author of the post a push and an in-app notice, a reply the author of the comment, never the writer (kind `Comment`, entity `Post`). The `comment.created` live event waits for the shared gym sender (#192).

**Likes (M7.7-B, #190).** `PUT` and `DELETE` on `/posts/{id}/like` and `/comments/{id}/like` answer `LikeStateDto { id, liked, likeCount }` and are idempotent: the like row is added or removed once (primary key, `ON CONFLICT DO NOTHING`) and the stored `likeCount` moves only when a row really changed, so a double tap, a retry or parallel taps count once. A story is 409 `Post.StoryNotLikeable` (like and unlike); a post members cannot see is 404 `Post.NotFound`; a deleted, hidden or unseen comment is 404 `Comment.NotFound`. A like sends no notification and no push: the author sees it in the counts only. `likedByMe` and `likeCount` already come with the feed and the comment lists.

Story replies go through the DM route (P.6L) with a `replyToStoryId` field, partners only.

### Media (F20)

| Method | Route | Who | Notes |
|---|---|---|---|
| POST | `/media/uploads` | member | Existing. Adds kind `Video` and `durationSeconds` (max 60; 422 `Media.VideoTooLong`); reels and stories 1080x1920. Kind `Document` (`application/pdf`, max 10 MB, `width` and `height` 0) needs `knowledge.manage` (403 `Media.DocumentNotAllowed`); the worker ends it `Ready`, or `Failed` when it is not a readable PDF |
| POST | `/media/{id}/uploaded` | owner | Existing |
| GET | `/media/{id}` | owner | Existing; `Processing` and `Ready` once the worker lands |

### M11 Knowledge base (F27)

Permission `knowledge.manage` (in `PermissionCatalog`): held by Admin and Manager. It also covers the escalation routes.

| Method | Route | Who | Notes |
|---|---|---|---|
| GET | `/knowledge/documents` | `knowledge.manage` | Offset page; title, source type, language, `status` (`Draft`, `Indexing`, `Indexed`, `Failed`), indexed at |
| POST | `/knowledge/documents` | `knowledge.manage` | Text (`title`, `content`, `language`) or PDF (`mediaAssetId`, `sourceType` `Upload`, no `content`). The asset is your own `Document` (404 `Media.NotFound`) and `Ready` (409 `Media.NotReady`, 422 `Media.Rejected`). No readable text, over 100 pages or 100,000 characters: the document is `Failed` |
| GET | `/knowledge/documents/{id}` | `knowledge.manage` | With chunk count |
| PUT | `/knowledge/documents/{id}` | `knowledge.manage` | Re-indexes only when the content hash changes. An uploaded document keeps its file (422 `Knowledge.FileNotChangeable`) |
| DELETE | `/knowledge/documents/{id}` | `knowledge.manage` | Removes its chunks |
| POST | `/knowledge/documents/{id}/reindex` | `knowledge.manage` | 202; status goes to `Indexing` |
| POST | `/knowledge/search` | `knowledge.manage` | Test search: query in, ranked chunks with scores out; this gym's chunks only |

## Yasser's routes (P.6Y)

Input from P.6Y (#57); Ali adds the stubs in S0.1 and Yasser reviews them. "Existing" routes are already in the API. ER column names follow v4.2 (#263).

- Response lists only what goes in payload. Paging fields are left out: "cursor page" and "offset page" follow the conventions above.
- Errors lists only the specific codes. 401, 403, 403 `Feature.Disabled` and 422 `Validation.Failed` (a missing or invalid field) apply everywhere.
- Key: the route accepts an `Idempotency-Key` header.
- ? marks an optional field.
- Feature key: named under each heading. No key means the routes are never switched off.
- Time-of-day values are `HH:mm` strings in gym-local time. A session response carries `startsAt` and `endsAt` (UTC) plus `localDate` and `localStartTime`. Staff write sessions in gym-local date and time.

### M1 Sign in, gyms and profile (F01, F02, F03)

Feature key: none.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | `/auth/register` | public | Existing. email, password, firstName?, lastName?, username?. No date of birth or gender at sign-up | userId. The app then signs in | 409 `User.EmailTaken`, 409 `Username.Taken`, 403 `Auth.SignUpClosed` |
| POST | `/auth/login` | public | Existing. identifier (email or username), password. The mobile app sends `X-Client: native` | accessToken, refreshToken, requiresMfa, mfaChallengeToken, mustChangePassword | 401 `Auth.InvalidCredentials`, 403 `Auth.AccountDeactivated` |
| POST | `/auth/refresh`, `/auth/logout`, `/auth/forgot-password`, `/auth/reset-password` | public or token | Existing, no change | Existing | Existing |
| GET | `/auth/my-workspaces` | member | Existing. The gym switcher | items[]: workspaceId, workspaceName, displayName, logoUrl, timeZone, roleName, isCurrent, isWorkspaceActive, hasDashboardAccess (true for a platform admin, or when the role grants `dashboard.access` in a gym; a Personal workspace and a Pending gym are false; independent of `isWorkspaceActive`; the same field on `GET /users/{id}/workspaces` is that user's access, not the caller's). `membershipStatus` (Pending, Active): a gym whose join request still waits (Status Pending) is listed with Pending, `isCurrent` false, so the switcher shows it greyed out as "waiting for approval"; the person cannot switch into it (`/auth/switch-workspace` refuses it, 403 `Auth.NoMembership`). Rejected and Left gyms are not listed. Only this route lists Pending gyms: `GET /workspaces` and `GET /users/{id}/workspaces` do not. The staff site drops Pending rows itself | |
| POST | `/auth/switch-workspace` | member | Existing. workspaceId, refreshToken (native) | New token pair for that gym | 403 `Auth.WorkspaceDeactivated` |
| POST | `/gyms/join/preview` | member | Writes nothing. Rate limited: 10 a minute per user, 60 a minute per address over all users (20 a minute per address with no token). code (gym code or member invite code, as on `/gyms/join`). POST, so the code stays out of URLs. gymName is the display name, else the name. The same 404 for every code that cannot be used (wrong, inactive, Personal workspace, suspended or deactivated gym) | gymName, logoUrl, address, description, codeKind (Gym, Member), requiresApproval (`GymSettings.JoinRequiresApproval`, ER v4.2) | 404 `Gym.InvalidJoinCode` (also for a person this gym blocked), 409 `Gym.AlreadyMember` (an Active or Pending membership), 403 `Gym.JoinNotAllowed` (support session; an API key gets 401, the route does not accept keys) |
| POST | `/gyms/join` | member | Existing. Rate limited: 5 a minute per user, 30 a minute per address over all users (20 a minute per address with no token). code (gym code or member invite code; a member code stores `ReferredByUserId`, and works only while that member is active; switching the gym's join code off also refuses member codes) | `{ gymId, status }` (was the plain gym id). status is Pending while the gym requires approval (a Pending, inactive membership) and Active otherwise. A person who is already waiting and joins again gets 200 `{ gymId, status: Pending }`, the same as the first time: nothing is written, no new notification, the request date does not change. If the gym turns approval off while someone waits, they stay Pending until staff decide. A Rejected or Left person asking again gets a new membership row (the old one stays as history). Two joins at once leave one row. A new Pending join notifies staff (see "M1 Gym discovery"); the directory limits do not apply | 404 `Gym.InvalidJoinCode` (also for a person this gym blocked), 409 `Gym.AlreadyMember` (the person is already Active), 403 `Gym.JoinNotAllowed` |
| GET | `/me/profile` | member | | userId, firstName, lastName, displayName, avatarUrl, username, memberNumber, bio, goals, experienceLevel, preferredTimes, dateOfBirth?, gender?, levelName, lookingForPartner, showOnLeaderboard, pushEnabled, inAppEnabled | |
| PUT | `/me/profile` | member | firstName, lastName, bio?, goals?, experienceLevel? (Beginner, Intermediate, Advanced), preferredTimes?, dateOfBirth? (`ddMMyyyy`), gender? | The updated profile | |
| PUT | `/me/preferences` | member | lookingForPartner?, showOnLeaderboard?, pushEnabled?, inAppEnabled?. An omitted field stays unchanged. There is no "Allow Direct Messages" switch | The four values | |
| POST, DELETE | `/users/me/avatar` | member | Existing | Existing | Existing |
| GET | `/me/invite-code` | member | | inviteCode (10 characters, made on first use) | |
| POST | `/gyms/mine/leave` | member | hideMyContent (bool). Hide covers posts, comments and chat messages. Unlike `POST /workspaces/{id}/leave`, it allows leaving the last gym. Ends the caller's Active membership: status Left, `LeftAt` set and, with hide on, `ContentHiddenAt` in the same save; neither is written again (a new join makes a new row). Access ends on the next request, the person leaves the gym's chat group and future bookings are released like a staff removal. A repeated call is 401 `Auth.WorkspaceAccessRevoked`. A support session, an API key or a person who is not Active has no membership to end | leftAt, contentHidden | 404 `Workspace.NotAMember`, 404 `Gym.NotFound` (a Personal workspace), 409 `Workspace.SoleAdmin` (the last Admin), 409 `Coach.HasFutureSessions` |
| PUT | `/gyms/mine/members/{userId}/content-hidden` | `users.manage` | hide (bool). The gym's side of the leave choice | userId, contentHidden | 404 `Member.NotFound`, 409 `Member.NotLeft` |
| GET | `/account/sessions` | member | Existing (settings and security) | Existing | |
| DELETE | `/account/sessions/{sessionId}` | member | Existing | Existing | |
| POST | `/users/me/change-password` | member | Existing | Existing | Existing |

The four `/me` routes above (M1.5-B) answer 404 `Gym.NotFound` in a Personal workspace and 404 `Member.NotFound` without a membership of one's own (support session).  `pushEnabled` and `inAppEnabled` are saved per gym (M10.0-B) and default to `true`; M10.3-B enforces them when notifications are sent. `levelName` is the first level until M4.0-B. `memberNumber` is null until something assigns it.

Explore has no route of its own. Each card reads its own feature (`/challenges`, `/leaderboards`, `/services`, `/partners/search`, `/shop/items`, the assistant). A card is hidden when its key is missing from `features` in the existing `GET /me/policy`. The gym switcher uses the two existing routes above. The dashboard no-access screen needs no new route.

### M1 Gym discovery (F02)

Feature key: none. Built in M1.21 to M1.23 (#603 to #615); none of these routes is a stub.

**Fixed lists.** City and amenities are codes from one backend catalog, `Core.Domain/Gyms/DirectoryCatalog.cs`, served with both names by `GET /directory/options`. Cities: `Beirut`, `Tripoli`, `Sidon`, `Tyre`, `Jounieh`, `Byblos`, `Zahle`, `Baalbek`, `Nabatieh`, `Aley`. Amenities: `Parking`, `Showers`, `Lockers`, `Pool`, `Sauna`, `SteamRoom`, `Cafe`, `Wifi`, `WomenOnlyArea`. Area is free text. A code is never renamed; a client shows a code it does not know as it is.

**Public fields.** Without an account a person sees only: gym id, name (display name, else name), logo, description, city, area, street address, map location (`latitude`, `longitude`: the gym's check-in point), gym-wide opening hours, amenities, and phone only when the gym turned "show phone" on (off by default). Everything else is private, including member data and counts, the join code, the QR token and a hidden phone. The DTOs are `DirectoryOptionsDto` (`cities[]`, `amenities[]` of `{ code, nameEn, nameAr }`), `DirectoryGymRowDto` (`gymId`, `name`, `logoUrl?`, `city`, `area?`) and `DirectoryGymDto` (`gymId`, `name`, `logoUrl?`, `description?`, `city`, `area?`, `address`, `latitude`, `longitude`, `openingHours[]`, `amenities[]`, `phone?`).

**In the directory** means: the gym turned listing on, it is usable (a Managed workspace, active and not suspended), and city, address, latitude and longitude are all set. Any other id is 404 `Directory.GymNotFound`, the same for an unknown, unlisted or suspended gym.

#### Public directory (anonymous)

No token needed; a token that is sent changes nothing. The only anonymous gym routes. Rate limited to 60 requests a minute per client address over the three routes together (429).

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/directory/options` | public | | `DirectoryOptionsDto` | |
| GET | `/directory/gyms` | public | Offset page; `search?` (max 100; part of the name, the area or the city name in either language), `city?` (a city code, exact), `area?` (max 100, part of the area). All filters must match; matching ignores case; an unknown city code gives an empty page | `DirectoryGymRowDto` page, ordered by name, then id | |
| GET | `/directory/gyms/{gymId}` | public | | `DirectoryGymDto` | 404 `Directory.GymNotFound` |

- Built (M1.22-B). `page` and `pageSize` as in every offset page (default 50, clamped to 100). `search` or `area` over 100 characters, or with a NUL character, is 422 `Validation.Failed`; a blank one is no filter. `%`, `_` and `\` are searched for literally. Search matches the name shown (display name, else name), never the other one.
- Over the limit is 429. The client address is the real one only behind the proxy with `ForwardedHeaders:Enabled`.

#### Listing settings

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/gyms/mine/listing` | gym admin | | `GymListingDto`: `isListed`, `name`, `logoUrl?`, `description?`, `city?`, `area?`, `address?`, `latitude?`, `longitude?`, `phone?`, `showPhone`, `openingHours[]`, `amenities[]` | 403 `Workspace.NotAdmin`, 403 `Gym.NotAGym` |
| PUT | `/gyms/mine/listing` | gym admin | `UpdateGymListingRequest`: `isListed`, `description?`, `city?`, `area?`, `address?`, `latitude?`, `longitude?`, `showPhone`, `openingHours[]`, `amenities[]` | `GymListingDto` | 403 `Workspace.NotAdmin`, 403 `Gym.NotAGym`, 422 `Listing.Incomplete`, 422 `Listing.CityNotAllowed`, 422 `Listing.AmenityNotAllowed`, 422 `Listing.InvalidHours` |

- Built (M1.21-B; hours and amenities M1.21-C). `openingHours` comes back ordered by weekday (Sunday first) then opening time, `amenities` in the order of the fixed list.
- PUT replaces the listing. A missing `isListed`, `showPhone`, `openingHours` or `amenities` is 422 `Validation.Failed` and changes nothing. An empty optional field clears it; an empty array clears the hours or amenities.
- `name`, `logoUrl` and `phone` are read only here: `/workspaces/mine/settings`, `/workspaces/mine/logo` and `/gyms/mine/settings` change them. `description`, `address`, `latitude` and `longitude` are the same `GymSettings` columns as in `/gyms/mine/settings`, whose request does not change. Moving the map location moves the check-in point.
- Listing is off by default. Turning it on needs city, address, latitude and longitude (422 `Listing.Incomplete`, with the missing fields in `errors`). Clearing one of them later through `/gyms/mine/settings` takes the gym out of the directory until it is filled in again.
- Limits: `description` as in gym settings, `area` max 100, `address` as in gym settings, latitude -90 to 90, longitude -180 to 180; latitude and longitude are set together or not at all (all 422 `Validation.Failed`).
- `openingHours[]`: `{ dayOfWeek, opensAt, closesAt }`, `dayOfWeek` by name, times gym-local `HH:mm`. `opensAt` is before `closesAt` (nothing runs past midnight; open all day is `00:00` to `23:59`), at most 3 ranges a day, ranges of one day do not overlap (422 `Listing.InvalidHours`). A day without a range is closed; no ranges at all means the gym did not give its hours. These are the gym's hours; space hours are separate and unchanged.
- `amenities[]`: codes from the list above, duplicates are dropped (422 `Listing.AmenityNotAllowed`). `city`: a code from the list (422 `Listing.CityNotAllowed`).

#### Join requests

A request from the directory ends in the same place as a join by code: a `WorkspaceMemberships` row with status `Pending`, decided on the Join requests tab.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | `/me/join-requests` | signed in, verified email | `SendJoinRequestRequest`: `gymId` | `MyJoinRequestDto`: `id`, `gymId`, `gymName`, `logoUrl?`, `source` (`Directory`, `Code`), `requestedAt` | 403 `JoinRequest.EmailNotVerified`, 404 `Directory.GymNotFound`, 409 `Gym.AlreadyMember`, 409 `JoinRequest.TooSoon`, 409 `JoinRequest.TooManyOpen`, 429 `JoinRequest.RateLimited`, 403 `JoinRequest.Unavailable`, 403 `Gym.JoinNotAllowed` |
| GET | `/me/join-requests` | signed in | | `items[]`: `MyJoinRequestDto`, pending only, newest first | 403 `Gym.JoinNotAllowed` |
| DELETE | `/me/join-requests/{id}` | signed in | | | 404 `JoinRequest.NotFound`, 409 `JoinRequest.NotPending`, 403 `Gym.JoinNotAllowed` |

- A directory request always creates a `Pending` membership, even when `JoinRequiresApproval` is off. The verified email is checked on the account itself, whatever the starter verification gate says; an account without an email cannot send. On all three routes a support session is 403 `Gym.JoinNotAllowed` and an API key is 401 (they do not accept keys).
- One waiting request per gym: sending again, also after a code join, returns the waiting one unchanged (no new row, no notification).
- GET lists every pending join of the caller, from the directory and from a code. DELETE cancels either: the membership becomes `Cancelled`, the row stays as history, and the person may ask again. Another person's id is 404. A request that was already approved, rejected or cancelled is 409 `JoinRequest.NotPending`; against a concurrent approve exactly one wins.
- Limits (M1.23-C), for directory requests only (never for code joins): at most 5 new requests per user in any hour, cancelled ones included (429); a 7-day wait after any rejection by that gym (409 `JoinRequest.TooSoon`); at most 3 waiting directory requests across all gyms (409 `JoinRequest.TooManyOpen`; waiting code joins do not count).
- A directory request and a code join are the same kind of membership row; `JoinSource` on it (`Directory`, `Code`) tells them apart.
- A `Cancelled` row is history only: it never appears on a staff route (`GET /gyms/mine/members/{userId}` of a person with nothing else is 404 `Member.NotFound`), and it does not stand in for an older `Left` or `Rejected` row.
- The handler checks in this order: credential, verified email, gym listed, already a member, waiting request (returned), hourly limit, 7-day wait, cap of 3, block.
- Staff with `checkin.manage` in that gym are notified once for each new pending join, from the directory or a code (M1.23-E): in-app and push through `IGymNotifier`, `entityType` `JoinRequest`, `entityId` the request id, with only the requester's display name. A repeat or an immediate join sends nothing, and neither app opens a page from it yet (#174).

#### Blocking

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/gyms/mine/blocks` | `checkin.manage` | Offset page | `BlockedPersonDto`: `userId`, `displayName`, `avatarUrl?`, `blockedAt`, `blockedByName?`; newest first | 403 `Gym.NotAGym` |
| PUT | `/gyms/mine/blocks/{userId}` | `checkin.manage` | | | 404 `Member.NotFound`, 409 `Block.ActiveMember`, 403 `Block.NotAllowed`, 403 `Gym.NotAGym` |
| DELETE | `/gyms/mine/blocks/{userId}` | `checkin.manage` | | | 403 `Block.NotAllowed`, 403 `Gym.NotAGym` |

- A block is per gym. PUT and DELETE are toggles: repeating changes nothing. Only a person with a membership row in this gym (any status) can be blocked, else 404. An Active member is 409 `Block.ActiveMember`: remove them first.
- Blocking rejects the person's pending request, from the directory or a code, with the normal rejection notice and no mention of a block. Unblocking does not bring it back.
- A blocked person cannot send a directory request (403 `JoinRequest.Unavailable`, a neutral answer) and cannot join or preview with a code (404 `Gym.InvalidJoinCode`, the same as a wrong code). They are never told, and they still see the public profile.
- Built (M1.23-C). As for removing a member, staff act only on people with a lower role than theirs, and an Admin also on an Admin (403 `Block.NotAllowed`). Only the join paths a person starts themselves are stopped: a staff add or an email invite still works and does not lift the block.
- To block from the Join requests tab the dashboard uses the row's `userId`; `JoinRequestRowDto.isBlocked` says whether that person is already blocked.

### M3 Services and booking (F06)

Feature key: `gym.services`.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/services` | member | Cursor page; kind? (Class, Personal), date? (gym-local) | id, name, kind, description, durationMinutes, price (null shows Included), requiresApproval, coaches[], nextSession (id, startsAt, spotsLeft). `services.manage` also sees inactive services and every field | |
| GET | `/services/{id}` | member | | The list fields plus defaultCapacity, spaceName, coaches[] (userId, displayName, avatarUrl, title) | 404 `Service.NotFound` |
| GET | `/services/{id}/sessions` | member | from, to (gym-local dates, max 31 days, not paged); coachUserId? | items[]: id, startsAt, endsAt, localDate, localStartTime, coach, spaceName, capacity, spotsLeft, status, myBookingId, myBookingStatus | 404 `Service.NotFound`, 422 `Session.RangeTooLong`, 422 `Gym.TimeZoneRequired` |
| POST | `/bookings` | member | Key. sessionId, note? | id, status (Requested, or Approved at once when the service needs no approval), session summary | 404 `Session.NotFound`, 409 `Booking.SessionFull` (also for a request: approved bookings already fill the session), 409 `Booking.AlreadyBooked`, 409 `Session.NotBookable` (cancelled, started or inactive service), 403 `Booking.NotAllowed` (API key or support session) |
| GET | `/me/bookings` | member | Cursor page; view (upcoming, pending, history) | id, status, serviceName, kind, coachName, spaceName, startsAt, localDate, localStartTime, note, canWithdraw, canCancel | Tabs: `upcoming` = Approved or Attended, session Scheduled and not yet ended, so it stays here while the class is running (soonest start first); `pending` = Requested or CancelRequested, session Scheduled and not started (soonest first); `history` = every other booking, including a Requested one whose session already started, an Approved one after its session ended, Attended, NoShow, Cancelled, Rejected, Withdrawn and bookings of cancelled sessions (newest session first). `canWithdraw` = Requested and not started; `canCancel` = Approved and not started (what a cancel does is decided by the cancel route). `take` is clamped like the other cursor routes. A member who is not Active gets 401; an API key or a support session gets 404 `Member.NotFound`, like `/me/profile` |
| POST | `/bookings/{id}/withdraw` | member (own) | | id, status (Withdrawn) | 404 `Booking.NotFound`, 409 `Booking.WithdrawNotAllowed` (only while Requested) |
| POST | `/bookings/{id}/cancel` | member (own) | | id, status: Cancelled when more than `BookingCancelWindowHours` before the start, otherwise CancelRequested for staff to decide | 404 `Booking.NotFound`, 409 `Booking.CancelNotAllowed` |
| GET | `/bookings` | `bookings.manage` | Offset page (pageSize clamped to 100); status?, from?, to? (gym-local dates, inclusive, on the session start), serviceId?, sessionId?, userId?, search? (member name or username) | id, status, member (userId, displayName, avatarUrl), serviceName, startsAt, localDate, localStartTime, coachName, note, decidedByName, decidedAt | 422 `Validation.Failed` if `from` is after `to`, 422 `Gym.TimeZoneRequired`. Order: `Requested` bookings of sessions not started first (oldest request first), then `Requested` ones whose session started (staff can only reject them), then the rest, newest session first. Bookings of cancelled sessions are listed |
| PUT | `/bookings/{id}/status` | `bookings.manage` | status (Approved, Rejected, Cancelled, Attended, NoShow), note? | id, status, decidedAt. Approval notifies the member | 404 `Booking.NotFound`, 409 `Booking.InvalidStatusMove`, 409 `Booking.SessionFull`, 409 `Session.NotBookable` (the moves are in the table below) |
| POST | `/services` | `services.manage` | name, kind, description, durationMinutes, defaultCapacity, requiresCoach, requiresApproval, price?, isActive | The new service | |
| PUT | `/services/{id}` | `services.manage` | Same as create. A service is switched off with isActive, never deleted | The updated service | 404 `Service.NotFound` |
| GET | `/spaces` | `services.manage` | | items[]: id, name, concurrentSessions, slotMinutes, isActive, hours[] (dayOfWeek, opensAt, closesAt) | |
| POST | `/spaces` | `services.manage` | name, concurrentSessions, slotMinutes?, isActive, hours[] | The new space | 422 `Space.InvalidHours`, 409 `Space.NameTaken` |
| PUT | `/spaces/{id}` | `services.manage` | Same as create. hours replaces the whole set | The updated space | 404 `Space.NotFound`, 422 `Space.InvalidHours`, 409 `Space.NameTaken` |
| GET | `/coaches` | `services.manage` or `availability.manage` | | items[]: userId, displayName, avatarUrl. A coach is an active member with the Coach role; ordered by name | 403 `Availability.NotAllowed` |
| GET | `/coaches/{userId}/availability` | `availability.manage` (own hours), else `services.manage` | | weekly[] (dayOfWeek, startTime, endTime), timeOff[] (id, startsAt, endsAt, reason) | 404 `Member.NotFound`, 403 `Availability.NotAllowed` |
| PUT | `/coaches/{userId}/availability` | same | weekly[]. Replaces the set | weekly[] | 404 `Member.NotFound`, 403 `Availability.NotAllowed`, 422 `Availability.InvalidRange`, 422 `Availability.Overlap` |
| POST | `/coaches/{userId}/time-off` | same | startsAt, endsAt, reason? | id, startsAt, endsAt, reason | 404 `Member.NotFound`, 403 `Availability.NotAllowed`, 422 `TimeOff.InvalidRange` |
| DELETE | `/coaches/{userId}/time-off/{id}` | same | | | 404 `Member.NotFound`, 403 `Availability.NotAllowed`, 404 `TimeOff.NotFound` |
| GET | `/sessions` | `services.manage` | from, to (gym-local dates, max 31 days, not paged); serviceId?, coachUserId?, spaceId?, status? | The `/services/{id}/sessions` fields plus serviceId, seriesId, bookedCount | 422 `Session.RangeTooLong` |
| POST | `/sessions` | `services.manage` | serviceId, coachUserId?, spaceId?, localDate, startTime, capacity?, repeatUntil? (makes a weekly series; 4 weeks of sessions are created now, a job adds the rest) | sessionId?, seriesId?, sessions[] created | 404 `Service.NotFound`, 404 `Space.NotFound`, 404 `Member.NotFound` (not a coach of this gym), 422 `Session.CoachRequired`, 422 `Session.OutsideCoachHours`, 409 `Session.CoachTimeOff`, 409 `Session.CoachBusy`, 409 `Session.SpaceBusy`, 422 `Session.InPast` |
| PUT | `/sessions/{id}` | `services.manage` | Move one session: localDate, startTime, coachUserId?, spaceId?, capacity?, notifyMembers. Its bookings stay | The updated session | 404 `Session.NotFound`, 409 `Session.AlreadyCancelled`, 409 `Session.NotEditable` (finished), 409 `Session.CapacityBelowBooked`, 409 `Session.ChangedMeanwhile` (another change replaced the coach or space after three tries; repeat the request), plus the 404, 409 and 422 codes of create |
| POST | `/sessions/{id}/cancel` | `services.manage` | notifyMembers (bool), reason? | id, status (Cancelled), bookingsCancelled | 404 `Session.NotFound`, 409 `Session.AlreadyCancelled` |
| POST | `/session-series/{id}/cancel` | `services.manage` | notifyMembers, reason? | seriesId, sessionsCancelled | 404 `Series.NotFound` |

**Spaces** (M3.2-B, #204; `GET`, `POST`, `PUT /spaces/{id}` are real):

- `GET /spaces` lists every space of the gym by name, switched-off ones included. There is no delete: a space is switched off with `isActive: false` and then refuses new sessions (404 `Space.NotFound`); sessions already in it stay.
- `name` is trimmed, 1 to 100 characters, unique in the gym (409 `Space.NameTaken`, also when two saves race). `concurrentSessions` is 1 to 100; `slotMinutes` is empty (any length) or 5 to 1440. These are 422 `Validation.Failed`.
- `hours` replaces the whole set in one transaction, and the space's own fields are written inside the same lock, so two saves of one space at once leave exactly one of the two requests. Each block opens before it closes (gym-local `HH:mm`), at most 14 blocks, none of them null, and blocks of one weekday must not overlap (touching is fine); otherwise 422 `Space.InvalidHours`. An empty list is allowed. The list returns hours ordered by weekday (Sunday first) then opening time.
- Opening hours and `slotMinutes` are stored and returned only. Creating or moving a session does NOT check them yet; the only space rule on a session is `concurrentSessions` (409 `Session.SpaceBusy`).

**Sessions** (M3.4-B, #178; `GET`, `POST`, `PUT /sessions/{id}`, `POST /sessions/{id}/cancel`, `POST /session-series/{id}/cancel` are real, and so is `GET /services/{id}/sessions`, M3.4-E #519):

- A session is `startsAt` + the service's duration. `spaceId` is optional and must be an active space of this gym (else 404 `Space.NotFound`); a space holds `concurrentSessions` overlapping sessions. A coach has one session at a time.
- `repeatUntil` makes a weekly series: sessions for the same weekday on 4 consecutive weeks (fewer when `repeatUntil` is earlier). If any week fails a rule nothing is created. The `SessionSeriesExtend` job keeps four weeks ahead (see Booking jobs).
- Create and move lock the coach and the space (advisory lock, one transaction), so two requests for the same coach cannot both pass the busy check. Move keeps the session length; a null coach, space or capacity keeps the current one; capacity cannot go below the places taken.
- Cancel marks the session and every open booking `Cancelled`. `notifyMembers` calls `IGymNotifier` (M10.1-B): each member gets an in-app notification and a push, following their two switches in that gym.

**Services** (M3.1-B, #176; `GET /services`, `GET /services/{id}`, `POST`, `PUT` are real; `/services/{id}/sessions` is real since M3.4-E, #519):

- No table links a service to a coach or a space, so both come from the service's upcoming `Scheduled` sessions: `coaches[]` is every coach of them (soonest first, `title` null until one is stored), `spaceName` is the space of the next one. A service without upcoming sessions has `coaches: []`, `spaceName: null`, `nextSession: null`.
- `nextSession` carries `startsAt` (UTC) and `localDate` / `localStartTime`, the gym's wall clock. Show the local pair; do not convert `startsAt` to the phone's zone. Both are null only for a gym without a usable time zone.
- `nextSession.spotsLeft` = capacity minus the places held (bookings `Approved`, `CancelRequested` or `Attended`), never below 0.
- The list is newest first. `date` keeps the services with a session that has not started yet on that gym-local day, and `nextSession` is then the first of that day (422 `Gym.TimeZoneRequired` when the gym has no time zone).
- An inactive service is 404 `Service.NotFound` without `services.manage`, like another gym's id.
- 422 `Validation.Failed`: name 1 to 100 characters, description at most 2000, `durationMinutes` 1 to 1440, `defaultCapacity` 1 to 1000, `price` null or 0 and up with at most 2 decimals, or a `cursor` the server did not send.

`POST /bookings/{id}/withdraw` and `POST /bookings/{id}/cancel` (M3.6-B, #180), a member on their own booking:

- Someone else's booking, a missing id and another gym's id are the same 404 `Booking.NotFound`. An API key or a support session is 403 `Booking.NotAllowed`.
- Both take the session row lock first (like booking and approving) and read the booking again under it, so two cancels of one booking, or a cancel and an approval, run in turn.
- Withdraw: only a `Requested` booking whose session is `Scheduled` and has not started, else 409 `Booking.WithdrawNotAllowed`. The booking becomes `Withdrawn` and the member can ask again.
- Cancel: only an `Approved` booking (a Requested one is withdrawn instead) whose session is `Scheduled` and has not started, else 409 `Booking.CancelNotAllowed`. More than `BookingCancelWindowHours` before the start (the gym setting, 12 when the gym has no settings row) it becomes `Cancelled` at once and the place is free; at or inside the window it becomes `CancelRequested`, still holds its place, and staff decide with `PUT /bookings/{id}/status`. A second cancel of a `CancelRequested` booking is 409.
- Staff are not notified of a cancel request yet (the notice to staff is not built); they find it in the bookings list.
- Both are activity-logged (`Booking` / `Withdrawn`, `Cancelled`, `CancelRequested`). Neither uses the Idempotency-Key: a repeat is a 409.

`GET /services/{id}/sessions` (M3.4-E, #519), any member, `gym.services`:

- `from` and `to` are gym-local dates, both included, at most 31 days (a range that ends before it starts is the same 422 `Session.RangeTooLong`); a gym without a time zone is 422 `Gym.TimeZoneRequired`. Sessions that start in that range come soonest first, all in one query.
- The service is checked first: another gym's id, an unknown id and an inactive service (unless the caller has `services.manage`) are the same 404 `Service.NotFound`.
- Every status is listed, so a cancelled session shows `status: Cancelled` and the app can grey it out. `spotsLeft` = capacity minus the `Approved`, `CancelRequested` and `Attended` bookings, never below 0 (a `Requested` one takes no place).
- `myBookingId` and `myBookingStatus` are the caller's own OPEN booking of that session (Requested, Approved, CancelRequested or Attended; the newest if there are several). A withdrawn, rejected, cancelled or no-show booking is not shown, so the member can book that session again. Another member's booking is never shown.
- `coachUserId` keeps only that coach's sessions.

Attendance has no route of its own: the server marks a booking Attended when the booked member checks in, and staff correct it with `PUT /bookings/{id}/status`.

**Booking jobs** (M3.9-B, #207). Four tracked jobs, run from the Jobs page. Each works gym by gym and skips gyms that are suspended or inactive, have no time zone, or have `gym.services` off.

| Job | When | What it does |
|---|---|---|
| `SessionSeriesExtend` | daily | Adds the sessions of every live series up to four weeks ahead (and `repeatUntil`). A week that fails a session rule (coach removed or away, space full) is left out and logged. A moved or cancelled session is not made again |
| `BookingReminders` | every 5 minutes | In-app notice and push for `Approved` bookings 24 hours and 1 hour before the start, once each; a moved session is announced again |
| `BookingNoShow` | hourly | After the gym-local day of the session: `Approved` becomes `Attended` with an accepted check-in that day, else `NoShow`. Looks 14 days back. Skips gyms with `gym.checkIn` off |
| `BookingExpireRequests` | every 10 minutes | A `Requested` booking whose session has started becomes `Rejected` with a note; the member is told if the session started in the last day |

**Attendance from check-in** (M3.8-B, #206). An accepted check-in marks the member's `Approved` bookings for the sessions of that gym-local day as `Attended` and stores `checkInId`, also before the session starts. A `NoShow` set by the system becomes `Attended`; a `NoShow` set by staff stays, and `CancelRequested` is left for staff. An early `Attended` booking stays in the `upcoming` tab until the session ends and can no longer be cancelled by the member. Cancelling the session, or the member leaving or being removed, cancels it; moving the session to another day turns it back into `Approved`.

**Staff status moves** (M3.7-B, #181; `PUT /bookings/{id}/status`, `bookings.manage`, feature `gym.services`). Any move not in this table is 409 `Booking.InvalidStatusMove`, also the same status again. "Started" means the session start time has passed.

| From | To | When | Place |
|---|---|---|---|
| Requested | Approved | before the start only, and the session must be Scheduled (else 409 `Session.NotBookable`) | needs a free place |
| Requested | Rejected | always (also after the start) | none |
| Approved | Cancelled | before the start only (after it staff use NoShow) | frees the place |
| Approved | Attended, NoShow | after the start only | Attended keeps it, NoShow frees it |
| CancelRequested | Cancelled | always (staff accept the member's request) | frees the place |
| CancelRequested | Approved | always (staff keep it; it already holds its place, no capacity check) | unchanged |
| Attended | NoShow | after the start only (correction) | frees the place |
| NoShow | Attended | after the start only (correction) | needs a free place |

Rejected, Withdrawn and Cancelled are final. A place is held by Approved, CancelRequested and Attended. A move that needs a free place answers 409 `Session.NotBookable` when the session is not Scheduled (or a Requested booking is approved after the start), and 409 `Booking.SessionFull` only when the session is really full. Every move stores `decidedBy`, `decidedAt` and the trimmed `note` (at most 500 characters, 422 otherwise). Approval, rejection and a cancel by staff call `IGymNotifier` (M10.1-B): the member gets an in-app notification and a push, following their two switches in that gym. A person whose join request was rejected is told too (the notice opts in to people with an inactive membership row). The route takes no `Idempotency-Key`: repeating a move is 409 `Booking.InvalidStatusMove`.

### M8 General channel and chats list (F22)

Feature key: `gym.chat`.

The General channel reuses the `/conversations/{id}` routes of the M8 Direct chat section (P.6L). What changes for General:

- `type` adds `General`.
- `GET /conversations/{id}` also returns `name`.
- Message items also return `senderName` and `senderAvatarUrl`, because General has many senders.
- Message `status` is `Sent`, `Deleted` (by the sender) or `Hidden` (by staff, shown as "removed by staff"). Messages of a member who left with the hide choice are left out of results.
- `replyToStoryId` on General answers 422 `Message.StoryReplyNotAllowed`.
- Server behaviour (M8.1-B): only an ACTIVE member of the gym may use the routes (a Pending, Left or Rejected person is refused with 401 `Auth.WorkspaceAccessRevoked`, a Personal workspace is 404 `Gym.NotFound`). The General channel is created on first use of `GET /conversations` (#193), one per gym; a direct chat id works only for its two partners (see "M8 Direct chat", M8.6-B); anyone else gets 404 `Conversation.NotFound`. A deleted message keeps its row but its text is never returned (empty `body`, `status` Deleted); the body is blanked in the database by the 30-day job (#246). Muting does not stop the live events: the app decides what to show.
- Live events: the hub joins `gym_{workspaceId}` on connect only for an active member of a gym with `gym.chat` on, and takes the connection out of the group when the membership ends (leave, removal call the hook; the join-request routes do not, because a Pending person never joins the group). Suspension of the gym and the `gym.chat` switch turning off do not call it: an open connection stays in the group until it reconnects, and the next connect does not join it. User deactivation does not call it either: an open connection stays until it reconnects, but the hub refuses a deactivated or deleted user on connect (no `user_` group, no gym group), even with a still valid access token. After a token for another gym (switch workspace) the app must reconnect the hub.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/conversations` | member | Cursor page; type? (General, Direct) | id, type, name, partner (userId, displayName, avatarUrl; Direct only), lastMessage (senderName, bodyPreview, sentAt, status), unreadCount, isMuted, isReadOnly, lastActivityAt | |
| GET | `/conversations/unread-count` | member | | total (for the tab badge) | |

Server behaviour (M8.2-B): General is on the first page only (made on first use), never when `type=Direct`, and does not count in `take` (default 20, at most 50; a missing, zero or negative value gives 20 and a larger one 50, the same as the messages route; a bad cursor is 422 `Validation.Failed`). Direct chats follow by last activity (last message, else creation). A chat whose partnership ended stays listed with `isReadOnly` true and its history; only a chat I left is hidden. `unreadCount` counts Sent messages of others after my last read and after the day I became an active member (approval date, else join date), at most 99 per chat and 99 for `total` (the app shows 99+); deleted, hidden and own messages never count. `bodyPreview` is the first 80 characters and empty for a deleted or hidden message. A muted chat keeps its own `unreadCount` but is left out of `total`. Messages of a member who left with their content hidden (the member's choice or the gym's) stay hidden in the list, the messages route and the unread count, but only those sent during that stay: from the row's `JoinedAt` up to the time the member left (`LeftAt`, else the hide time); messages sent after the member joined again are visible. Each stay has its own choice, so a member who left twice has each stay hidden or kept by its own row. Whoever writes `LeftAt` must set it once at the leave and never rewrite it.
| POST | `/moderation/messages/{id}/hide` | `moderation.manage` | reason (required, at most 1000 characters) | id, status (Hidden; Deleted when the sender already deleted it) | 404 `Message.NotFound`, 422 `Message.NotModeratable` (General only; direct messages go through report cases), 422 `Validation.Failed` |
| POST | `/moderation/messages/{id}/restore` | `moderation.manage` | | id, status (Sent; Deleted when the sender deleted it) | 404 `Message.NotFound` |

Server behaviour (M8.7-B): a message of another gym is 404 `Message.NotFound`. Hide and restore are idempotent: hiding a Hidden message, or restoring one that is not Hidden, changes nothing, sends no event and answers the real status. Decision: a message the sender deleted stays `Deleted` on hide and on restore, so a restore can never bring back text the sender removed. A real change sends `message.deleted` with the new status (Hidden or Sent) to the gym group, and the activity log gets `Message` `Hidden` or `Restored` with the staff user, the conversation id and the reason (never the message text). The reason is not stored on the message.

The staff moderation page reads `GET /conversations/{generalId}/messages`, so it needs no list route of its own.

### M9 Reports and cases (F24)

Feature key: `gym.reports`.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | `/reports` | member | targetType (Post, Comment, Message; reels and stories are Posts), targetId, reason (Spam, Harassment, Inappropriate, Other), details? | id, caseId. A second report on the same item joins the open case | 404 `Report.TargetNotFound` (also for another gym's id, or a chat the reporter is not in), 409 `Report.AlreadyReported` |
| GET | `/report-cases` | `moderation.manage` | Offset page; status? (Open, InReview, Resolved, Dismissed), targetType? | id, targetType, status, reportCount, firstReportedAt, reportedUser (userId, displayName, avatarUrl), preview (text copy, thumbnailUrl?) | |
| GET | `/report-cases/{id}` | `moderation.manage` | | The list fields plus content (current text or media, contentStatus: Visible, Hidden, Deleted), reports[] (reporter, reason, details, reportedTextCopy, createdAt), actions[] (action, byName, note, createdAt) | 404 `ReportCase.NotFound` |
| POST | `/report-cases/{id}/actions` | `moderation.manage` | action (HideContent, RemoveContent, RestoreContent, WarnMember, Dismiss, Note), note? | id, status, the new action. HideContent, RemoveContent, RestoreContent and WarnMember set Resolved; Dismiss sets Dismissed; Note sets InReview. WarnMember sends the member a notification | 404 `ReportCase.NotFound`, 409 `ReportCase.ActionNotApplicable` |

`Note` is not in `ModerationActions.Action` in ER v4.2 yet; the ER needs one more value.

### M10 Comeback (F16)

Feature key: `gym.comeback`. Permission: `notifications.manage`.

The daily scan is a job on the Jobs page and has no route. A member sees only the resulting notification.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/comeback/rules` | `notifications.manage` | | items[]: id, name, inactiveDays (14), minStreakWeeks (2), lookbackDays (56), cooldownDays (30), messageTemplate, holdoutPercent (20), isEnabled | |
| POST | `/comeback/rules` | `notifications.manage` | Same fields without id | The new rule | 422 `Comeback.InvalidRule` |
| PUT | `/comeback/rules/{id}` | `notifications.manage` | Same. A rule is switched off with isEnabled | The updated rule | 404 `Comeback.RuleNotFound`, 422 `Comeback.InvalidRule` |
| GET | `/comeback/cases` | `notifications.manage` | Offset page; status?, ruleId? | id, member (userId, displayName, avatarUrl), ruleName, detectedAt, lastCheckInDate, daysInactive, status, studyGroup (null until approved), approvedByName, approvedAt, trackingEndsAt, returned | |
| POST | `/comeback/cases/approve` | `notifications.manage` | caseIds[] (1 to 500), message? (replaces the rule text for this approval) | approved, treatment, holdout. About `holdoutPercent` of the approved cases are held out at random and get no message | 404 `ComebackCase.NotFound`, 409 `Comeback.CaseNotPending` |
| POST | `/comeback/cases/reject` | `notifications.manage` | caseIds[] | rejected | 404 `ComebackCase.NotFound`, 409 `Comeback.CaseNotPending` |
| GET | `/comeback/results` | `notifications.manage` | ruleId?, from?, to? (by approval date) | treatment and holdout, each with total, returned, stillTracking, returnRate (14-day window) | |

There is no campaign table: a campaign is the set of cases approved together, and `StudyGroup` is set at approval, so the column is nullable until then.

**Rules, cases and the daily scan** (M10.5-B, #230). All routes are 403 `Gym.NotAGym` outside a gym and 403 `Feature.Disabled` while `gym.comeback` is off. `Comeback.InvalidRule`: name 1 to 100, message 1 to 1000, inactiveDays 1 to 365, minStreakWeeks 1 to 52, lookbackDays 1 to 730, cooldownDays 0 to 730, holdoutPercent 0 to 100. The `ComebackScan` job (daily, 03:00 UTC, "today" is each gym's own date) makes a `PendingApproval` case for an active member (the gym's Member role) whose newest accepted check-in is `inactiveDays` or more old and who reached `minStreakWeeks` (the points streak definition) in the `lookbackDays` before it. It skips a member with an open case (PendingApproval, Approved, Sent, Tracking) or with a case detected within `cooldownDays`. When several enabled rules match, the one with the longest `inactiveDays` wins. A case still waiting for approval whose member checks in again becomes `Returned` at the next scan.

### M11 Assistant and escalations (F08)

Feature key: `gym.ai.assistant`. Switching it off is the kill switch.

The suggested questions on the assistant screen are client text, so they have no route. The answer comes back in the same response as the question; there is no streaming in V1.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | `/assistant/conversations` | member | | id, title, status | |
| GET | `/assistant/conversations` | member (own) | Cursor page | id, title, status, updatedAt, lastMessagePreview | |
| GET | `/assistant/conversations/{id}` | member (own) | | id, title, status, escalation? (id, status, question, createdAt, answeredAt) | 404 `Assistant.ConversationNotFound` |
| GET | `/assistant/conversations/{id}/messages` | member (own) | Cursor page, newest first | id, role (User, Assistant, Staff), content, createdAt, citations[] (rank, documentId, title, sourceType, snippet), canEscalate (low confidence) | 404 `Assistant.ConversationNotFound` |
| POST | `/assistant/conversations/{id}/messages` | member (own) | content (max 1000 characters) | userMessageId, assistantMessage (as above) | 404 `Assistant.ConversationNotFound`, 429 `Assistant.RateLimited`, 429 `Assistant.BudgetExceeded`, 503 `Assistant.Unavailable` |
| POST | `/assistant/conversations/{id}/escalations` | member (own) | messageId (the member's question) | id, status (Open), reason (LowConfidence or UserAsked), createdAt | 404 `Assistant.ConversationNotFound`, 404 `Escalation.QuestionNotFound`, 409 `Escalation.AlreadyOpen` |
| GET | `/assistant/escalations` | `knowledge.manage` | Offset page; status? (Open, Answered, Closed) | id, status, reason, member (userId, displayName, avatarUrl), question, createdAt, assignedToName, answeredAt | |
| GET | `/assistant/escalations/{id}` | `knowledge.manage` | | The list fields plus draftReply and the conversation's recent messages with citations | 404 `Escalation.NotFound` |
| POST | `/assistant/escalations/{id}/answer` | `knowledge.manage` | content | id, status (Answered), answerMessageId. Notifies the member | 404 `Escalation.NotFound`, 409 `Escalation.NotOpen` |
| POST | `/assistant/escalations/{id}/close` | `knowledge.manage` | reason? | id, status (Closed) | 404 `Escalation.NotFound`, 409 `Escalation.NotOpen` |

**Escalations** (M11.5-B, #201). `messageId` must be a question of the member in that conversation (an assistant or staff message, another conversation's message and an unknown id are 404 `Escalation.QuestionNotFound`; someone else's conversation is 404 `Assistant.ConversationNotFound`). `reason` is `LowConfidence` when the assistant answered that question with low confidence (the same rule as `canEscalate`), else `UserAsked`. One open escalation per conversation (409 `Escalation.AlreadyOpen`, also against a parallel request); the conversation becomes `Escalated`. After the escalation is saved the server makes the staff draft (`draftReply`) in the same request: one hybrid search and one model call, logged in `AiUsageLogs` (feature Assistant, the member as user); the draft has no citation markers and is best effort (no model, a failed search or a failed call leaves `draftReply` null and the escalation still succeeds). Staff routes need `knowledge.manage` and the `gym.ai.assistant` feature; the list shows open escalations first, newest first inside each group, `recentMessages` is the last 10 messages oldest first. `answer` (content 1 to 2000) adds a `Staff` message to the conversation, moves the escalation to `Answered` (`assignedToName` = the staff member) and notifies the member (`EntityType` `AssistantConversation`); `close` (reason max 200, kept only in the activity log) moves it to `Closed` and notifies nobody. Both are one conditional update, so an answer racing another answer or a close has one winner (the loser is 409 `Escalation.NotOpen`), and both put the conversation back to `Open`, so the member may escalate again. The member sees the state in `GET /assistant/conversations/{id}` (`escalation.status` Open, then Answered) and the reply in the messages with role `Staff`. Another gym's escalation is 404 `Escalation.NotFound`. No staff notice is sent when an escalation is made (the list is the inbox). No migration.

Citation numbers outside the retrieved set are rejected on the server, so every `rank` in a message points to a real source.

**Conversations and questions** (M11.4-B, #184). Conversation routes are the caller's own (another member's id, another gym's id and an unknown id are all 404 `Assistant.ConversationNotFound`); every route needs an active member of the session gym and the `gym.ai.assistant` feature. A question is sent as: (1) with earlier messages in the conversation, a model call rewrites it as a standalone question (a failed rewrite falls back to the member's own words); (2) the hybrid search (vector plus words) returns up to 20 chunks of this gym; (3) reciprocal rank fusion (k = 60) over the vector ranking and the word ranking keeps the best 5 as numbered sources, and a chunk with a vector similarity under 0.25 is not a source (a shared word is not enough: the word search keeps stop words); (4) with no source the answer is a fixed text and no model is called; otherwise the model answers from the sources only and cites them as `[n]`; (5) every cited number outside `1..sources` is removed from the text and never stored; `[1, 2]`, `[1-3]`, `[Source 2]` and Arabic-Indic digits are read too and written back as `[1][2]`... in Western digits. `canEscalate` is true for an answer whose best CITED source similarity (stored as `TopScore`, null when nothing valid is cited) is under 0.45, or that cites nothing, or that had no source; it does not depend on the chunks still existing, so re-indexing a document does not change it (an old answer's `[1]` can then point to a removed chunk and show no citation: needs its own ticket). A cursor that is not ours is 422 `Validation.Failed`. The question and the answer are stored together, and only after the whole answer succeeded: a provider failure is 429 `Assistant.RateLimited` (the provider said "too many") or 503 `Assistant.Unavailable` (no model set up, the provider is down or refused, or its answer was empty) and leaves the conversation unchanged. The first question names the conversation. Each model call writes an `AiUsageLogs` row (feature Assistant), also a failed one. `Assistant.BudgetExceeded` and the per-member rate limit are not built (#203); no trace id is written yet (Langfuse is not wired) and so nothing is masked. The 20 to 30 question quality check needs the real model and key: `AssistantChatTests` runs 24 questions with fake vectors and checks the pipeline only.

### Points for Ali (from P.6Y)

- HTTP 429 and 503 are in the conventions and in `ResultToActionResultMapper` (`ErrorType.TooManyRequests`, `ErrorType.ServiceUnavailable`); the assistant routes use both.
- Time-of-day values (`HH:mm`, gym-local) need a line in the Times convention, like the date-only values.
- The conversation type is `General` in the API; ER v4.2 names the column value `GymChannel`.
- `ModerationActions.Action` needs the value `Note`; `ComebackCases.StudyGroup` must be nullable.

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
| POST | `/check-ins` | member | Key. qrToken, latitude?, longitude? (both empty when location is denied) | id, checkedInAt, localDate, pointsEarned, breakdown[] (label, points), balance, weekVisits, weekTarget, streakWeeks, newBadges[] | 422 `CheckIn.LocationDenied`, 422 `CheckIn.TooFar`, 422 `CheckIn.QrInvalid`, 409 `CheckIn.AlreadyToday`, 403 `CheckIn.NotAllowed` |
| GET | `/me/check-ins` | member | Cursor page | id, checkedInAt, pointsEarned (accepted check-ins only, newest first) | 422 `Cursor.Invalid` |
| GET | `/check-ins` | `checkin.manage` | Offset page; from, to, userId?, status?, method? | id, userId, memberName, checkedInAt, localDate, status, refusalReason, method, distanceMeters, correctedByName, correctionReason | |
| POST | `/check-ins/corrections` | `checkin.manage` | userId (from `/gyms/mine/members/lookup`), localDate, reason (max 200) | id, localDate, method (StaffCorrection), pointsEarned | 404 `Member.NotFound`, 409 `CheckIn.AlreadyToday`, 422 `CheckIn.DateInFuture` |
| GET | `/gyms/mine/check-in-qr` | `checkin.manage` | | qrToken, gymName | 404 `Gym.SettingsNotFound` |
| POST | `/gyms/mine/check-in-qr/rotate` | `checkin.manage` | | qrToken; the old one stops working at once | 404 `Gym.SettingsNotFound` |
| GET | `/gyms/mine/join-code` | `checkin.manage` | | joinCode, joinCodeActive | 404 `Gym.SettingsNotFound` |
| POST | `/gyms/mine/join-code/regenerate` | gym admin | | Existing: joinCode, joinCodeActive | 403 `Workspace.NotAdmin`, 403 `Gym.NotAGym`, 422 `Gym.TimeZoneRequired` |

An error carries no payload, so the "already checked in" screen reads the time from `GET /check-ins/status`.

### M4 Points, levels and leaderboards (F11)

Feature key: `gym.checkIn`.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/me/points` | member | | balance, lifetimePoints, level (number, name, minLifetimePoints), nextLevel (same fields, null at the top), pointsToNextLevel, streakWeeks, bestStreakWeeks (`MemberPoints.BestStreakWeeks`, ER v4.2; the profile's streak card reads it here), weekVisits, weekTarget, weekDays[], weekBonuses[] (visits, points), activeDoubleWindow (name, endsAt, multiplier) | 500 `Points.LevelsMissing` |
| GET | `/me/points/transactions` | member | Cursor page; direction? (earned, spent) | id, occurredAt, points, reason, title, detail, originalPoints? (the amount before the daily cap cut it, null otherwise), multiplier? (2 inside a double-points window, null otherwise); ER v4.2 `PointTransactions` | 422 `Cursor.Invalid` |
| GET | `/leaderboards` | member | period (month, all) | periodStart, periodEnd (null for all), entries[] (top 10: rank, userId, displayName, avatarUrl, levelName, points), me (rank, points, isHidden). Ties share a rank (1, 1, 3). Only active members with the Member role who have not switched `showOnLeaderboard` off are ranked; staff, former and opted-out members never appear, and an opted-out caller gets `me.isHidden` true, no rank and their own points. `month` is the gym-local calendar month and counts earned points from the ledger (spends and shop refunds do not count); `all` reads lifetime points. Members with 0 points are not ranked. The top 10 is cached 60 seconds and cleared when points are earned. | 422 `Gym.TimeZoneRequired` (month) |
| GET | `/point-rules` | `points.rules.manage` | | items[]: code, points, isEnabled | |
| PUT | `/point-rules/{code}` | `points.rules.manage` | points, isEnabled | The updated rule | 404 `PointRule.NotFound` |
| GET | `/double-points-windows` | `points.rules.manage` | | items[]: id, name, startsAt, endsAt, multiplier | |
| POST | `/double-points-windows` | `points.rules.manage` | name, startsAt, endsAt, multiplier | The new window | 409 `DoublePoints.Overlaps` |
| PUT | `/double-points-windows/{id}` | `points.rules.manage` | Same as create | The updated window | 404 `DoublePoints.NotFound`, 409 `DoublePoints.Overlaps` |
| DELETE | `/double-points-windows/{id}` | `points.rules.manage` | | | 404 `DoublePoints.NotFound` |
| GET | `/gyms/mine/members/{userId}/points` | `points.adjust` | cursor, take | balance, lifetimePoints, levelName, transactions (cursor page, same rows as `/me/points/transactions`, with originalPoints? and multiplier?) | 404 `Member.NotFound` |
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

A product's `photoUrl` is set only once its photo is `Ready` (the processing worker replaces the original); a photo that is `Uploaded` or `Processing` can already be saved on a product and shows as null until then. A sold-out product stays in the list with `isInStock: false`. A member never sees a switched-off product (404 `Shop.ItemNotFound` on its detail). Switching a category off does not hide its products: they stay visible while the product itself is active.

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

The inbox follows the session gym: `GET /notifications` (with `totalCount` and `unreadCount`), `GET /notifications/unread-count`, the count pushed after a notification is read, and `PUT /notifications/read-all` act on the member's notifications of the session gym plus those that belong to no gym (security alerts, platform messages), which show in every gym. After a switch to another gym, that gym's notifications show. Read, archive and delete by id still act on the caller's own notification, whatever its gym. A join decision (including a rejection) is stored with no gym, so the person reads it from any gym. Live events and the count pushed after read-all or mark-read still go to all of the member's devices (read-all pushes 0), so a badge on a device in another gym can be wrong until the app reads the count again.

### M1 Staff shortcuts and member profile (F05, F03)

Feature key: none.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/staff/shortcuts` | `bookings.manage`, `shop.fulfil` or `checkin.manage` | | pendingBookings, openReservations, todaysCheckIns, pendingJoinRequests (counts; null without that permission; the join requests count needs `checkin.manage`, its list is `GET /gyms/mine/join-requests`) | 403 `Staff.NoShortcuts`, 403 `Gym.NotAGym` |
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

`GET /partner-requests` lists every status, newest first; `userId` is the other member. A Pending request past `expiresAt` is returned as `Expired`. A Pending request from or to someone who is no longer an active member is left out.

### M8 Direct chat (F23)

Feature key: `gym.chat`.

Proposed as one set of routes shared with the General channel (Yasser, #192). The chats list is Yasser's (#193).

Server behaviour (M8.6-B): the routes below also serve a direct chat, for its two participants only. Another member of the gym, a person of another gym and a chat the caller left are all 404 `Conversation.NotFound`. A direct chat is created by accepting a partner request (M8.4-B) and is never made here. `GET /conversations/{id}` returns `partner` and `partnerLastReadAt` (the partner's last read time, for seen ticks; null until they read). A message body is 1 to 2000 characters after trimming (422 `Validation.Failed`). Deleting your own message is a soft delete: it keeps its place with `status` Deleted and an empty `body`, and only the sender may do it (404 `Message.NotFound` for the partner); the text itself is blanked in the database by the 30-day job (#246). Once the partnership ends the chat is read-only: history stays, sending is 409 `Conversation.ReadOnly`; read, mute and delete still work. `replyToStoryId` must be a live (Published, not past `expiresAt`, not hidden because its author left with the content hidden) story of the other partner, else 404 `Story.NotFound` (also for your own story, someone else's story, an expired one or an unknown id); in General it stays 422 `Message.StoryReplyNotAllowed`. A message carries `replyToStory` (`storyId`, `thumbnailUrl?`, `isExpired`): once the story is no longer live, `isExpired` is true and there is no thumbnail. Live events go to the `user_{id}` groups of the two partners only (never to the gym group). Mute is per person and does not stop the events. No push or in-app notice is sent for a new direct message yet.

| Method | Route | Who | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | `/conversations/{id}` | participant | | id, type, partner, isReadOnly, isMuted, partnerLastReadAt (for seen ticks) | 404 `Conversation.NotFound` |
| GET | `/conversations/{id}/messages` | participant | Cursor page | id, senderUserId, body (empty when deleted), status, sentAt, replyToStory | 404 `Conversation.NotFound` |
| POST | `/conversations/{id}/messages` | participant | body (max 2000 characters), replyToStoryId? (partners only) | The new message | 404 `Conversation.NotFound`, 404 `Story.NotFound`, 409 `Conversation.ReadOnly` |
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
| POST | `/coach/plans` | member | goal, experienceLevel, preferredTimes, notes? | id, status, goal, summary, disclaimer, items[] (id, title, note, serviceId, sessionId, startsAt, coachName, price, requiresApproval) | 422 `Coach.NoMatchingSessions`, 429 `Coach.RateLimited`, 503 `Coach.Unavailable` |
| GET | `/coach/plans/{id}` | member (own) | | Same as create | 404 `Coach.PlanNotFound` |
| POST | `/coach/plans/{id}/accept` | member (own) | | id, status | 404 `Coach.PlanNotFound`, 409 `Coach.PlanNotDraft` |
| POST | `/coach/plans/{id}/decline` | member (own) | | id, status | 404 `Coach.PlanNotFound`, 409 `Coach.PlanNotDraft` |
| POST | `/coach/plans/{id}/bookings` | member (own) | Key. itemIds[] (1 to 7) | results[]: itemId, bookingId, bookingStatus, errorCode | 404 `Coach.PlanNotFound`, 409 `Coach.PlanNotAccepted`, 422 `Validation.Failed` |
| GET | `/ai-usage` | gym admin | from, to | totals, items[]: date, feature, requests, promptTokens, completionTokens, costUsd | 403 `Workspace.NotAdmin` |

**Plan your week** (M11.8-B, #232; `POST` and `GET /coach/plans/{id}` are real; accept, decline and bookings are M11.9-B, #233). Any active member of the session gym with `gym.ai.coach` on. The model gets three tools that read only this gym (`list_services`: active services; `list_sessions`: upcoming sessions with a free place, optionally one service and the next 1 to 14 days, with gym-local day and time; `get_my_profile`: goals, level and preferred times) and may call them at most 4 times in all; after the fourth call the model is called once more without tools and has to answer. It answers with JSON (`summary` and picked `sessionId`s with a note). A pick counts only if `list_sessions` showed that session to the model, each session once, at most 7, soonest first; anything else is dropped, so a plan never holds another gym's service or an invented session. `title` is the service name. With no valid pick the answer is 422 `Coach.NoMatchingSessions` and nothing is saved; a model that is missing, down or answers something that is not a plan is 503 `Coach.Unavailable`, a provider refusal is 429 `Coach.RateLimited`. The plan is saved as `Draft` with its items; `disclaimer` is always the same fixed text. One `AiUsageLogs` row (feature Coach) holds the summed tokens and cost of the whole run, also a failed one. A gym with no time zone is 422 `Gym.TimeZoneRequired`. Not built: a per-member rate limit and budget (#203), a Langfuse trace id.

**Confirm and book** (M11.9-B, #233). Nothing is booked until the member confirms. `accept` and `decline` are one conditional update from `Draft` (of two parallel answers only one wins; later ones are 409 `Coach.PlanNotDraft`; a missing or someone else's plan is 404 `Coach.PlanNotFound`). `POST /coach/plans/{id}/bookings` works only on an `Accepted` plan (409 `Coach.PlanNotAccepted`) and takes 1 to 7 `itemIds`. Each item is booked by the ordinary booking command as the member (`CreateBookingCommand`), so it follows every booking rule and its service's approval rule: `Requested` when the service needs approval, else `Approved` at once. The booking is stored with `Source` `AiCoach` and its id is kept on the plan item. The answer is 200 with one result per item in request order (duplicates are answered once): `bookingId` and `bookingStatus`, or `errorCode` (any booking error such as `Booking.SessionFull`, `Booking.AlreadyBooked`, `Session.NotBookable`, or `Coach.ItemNotFound` for an id that is not an item of this plan). One failing item never stops the others, and a repeat returns the existing booking of an item instead of booking it again. The route takes the `Idempotency-Key` header. No migration: `Bookings.Source` and `CoachPlanItems.BookingId` already exist.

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
| `message.created` | `gym_{workspaceId}` for General, `user_{id}` of both partners for Direct | `{ conversationId, messageId, senderUserId }` | New chat message |
| `message.deleted` | same as `message.created` | `{ conversationId, messageId, status }` | A message was deleted by its sender, or hidden or restored by staff |
| `conversation.read` | same as `message.created` | `{ conversationId, userId, lastReadAt }` | Seen ticks and the unread badge |

Chat events: `message.created`, `message.deleted` and `conversation.read` are listed above (P.6Y). Train-together events are added by their owner (P.6L).
