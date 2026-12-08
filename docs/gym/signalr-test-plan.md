# SignalR test plan for Android (General channel chat)

Status: plan only. No Flutter code, no backend change. Written from the code at the time of writing; anything not read in code is marked "unknown (verify)".

## What exists today (verified in code)

- Hub `NotificationHub` at `/api/v1/hubs/notifications` (`Core.Api/Hubs/NotificationHub.cs`), `[Authorize]`, registered with `AddSignalR()` and `MapHub` in `Core.Api/Program.cs`. A second hub, `JobsHub`, is platform-admin only.
- The browser sends the access token as the `access_token` query string. `JwtBearerEvents.OnMessageReceived` accepts it only for the two hub paths.
- The web client (`Core.Client/src/hooks/useNotificationHub.ts`) uses `accessTokenFactory: () => tokenProvider.getToken()` and `withAutomaticReconnect()`.
- On connect the user joins the group `user_{userId}`. The hub refuses a user who must change credentials. Revoke-all-sessions aborts live connections and broadcasts `session.revoked`.
- Access tokens live 15 minutes (`Jwt:ExpiresInMinutes`). The refresh token is an HttpOnly cookie with `Path=/api/v1/auth` (see "Open questions" for the mobile consequence).
- There is NO chat hub, no `General` channel code and no message endpoint yet. The data model has `Conversations` (a General channel per gym) in `docs/gym/er-diagrams.md`, module 8. Step 3 onward needs that slice.

## Test plan

Setup: one Android emulator or device (client A), a second client B (a second emulator, or the web client), one gym, both users members, chat feature switch on.

| # | Step | Expected result | What a failure means |
|---|------|-----------------|----------------------|
| 1 | Sign in on A (password login, then MFA if on) | Access token in the body, refresh credential stored by the app | Login contract differs for mobile (see prompt 9, native login mode). Stop: nothing below is testable |
| 2 | Connect A to the hub with the access token | Negotiate succeeds, WebSocket opens, `OnConnectedAsync` runs, A is in `user_{id}` | 401 on negotiate: token not reaching the server (query string or header not sent). Connection opens then drops: the user is flagged `MustChangeCredentials`, or the workspace is suspended |
| 3 | A sends a message to General (HTTP `POST`, the hub only pushes) | 201, message stored with the gym's `WorkspaceId` | 403 `Feature.Disabled`: switch off. 404/403: A is not a member of that gym |
| 4 | B (same gym) receives it on the hub | Event arrives in under 2 s | No event: B not in the gym group, or the push is sent to the wrong group. Delivered to another gym's user is a tenancy bug (blocker) |
| 5 | Cross-gym check: C in another gym does not receive it | Nothing arrives | Any delivery is a data leak (blocker) |
| 6 | Turn off A's network for 30 s (airplane mode), B sends two messages meanwhile | A shows "reconnecting". The client does not crash | A believes it is connected for minutes: keep-alive and timeout values are too long (unknown (verify), defaults) |
| 7 | Restore A's network | Automatic reconnect within the retry schedule, a fresh token is used by the token factory | No reconnect after the retries are exhausted: the app must restart the connection itself |
| 8 | A fetches missed messages with a normal API call (`GET` messages after the last id seen) | The two missed messages appear, once each, in order | Missing or duplicated messages: the hub is not a delivery guarantee, the fetch must be the source of truth and de-duplicate by message id |
| 9 | Token expiry while connected (wait 15 min, or shorten `Jwt:ExpiresInMinutes` in a test run) | An open connection stays open (the token is checked at connect, not per message). The next reconnect or API call needs a fresh token | Hub rejects the reconnect with the old token: the token factory returned a stale token. Refresh first, then reconnect |
| 10 | Revoke-all-sessions or logout on another device while A is connected | A receives `session.revoked` or is aborted, then goes to sign-in | A stays connected after revocation: the registry did not abort it (backend bug) |
| 11 | App goes to background for 5 minutes, then returns | Reconnect and fetch (as step 8). Android may kill the socket in the background | Treat the socket as unreliable in background: rely on push (step 12) |
| 12 | Push covers the gap: B sends while A is in background | A gets a push; opening it fetches the message | No push: device not registered (`PushDevices`) or Firebase not configured (unverified, see Phase 7) |

## Fallback if SignalR is unreliable on Android

Server-sent events for downstream, plain HTTP `POST` for upstream, push for background.

What changes in the backend:
1. A `GET` SSE endpoint (`text/event-stream`) per user, authorised with the normal bearer header (mobile can set headers, so no query-string token is needed). The same `INotificationPusher` seam gets a second implementation.
2. Messages stay `POST` as in step 3 (no change).
3. A resume point: the client sends `Last-Event-ID`, the server replays from the message id (needs a stable ordered id on messages).
4. Proxy settings must not buffer responses (Caddy and the Vite proxy). Unknown (verify) for the staging Caddy config.
5. Revocation: the SSE loop must close on revoke, like `HubConnectionRegistry` does for hubs.
6. Push is unchanged and stays the background path.

Recommendation: test steps 1 to 12 on SignalR first. Keep the HTTP fetch of step 8 as the source of truth in both designs, so switching transport changes only delivery, not correctness.

## Open questions (do not guess)

- Mobile login (prompt 9, skipped in this run): the refresh token is a cookie scoped to `/api/v1/auth`. Whether the app uses a cookie jar or a body token is unknown (verify).
- Keep-alive and server timeout values: framework defaults assumed, not read from config (verify).
- The chat slice (endpoints, group names per gym) does not exist, so steps 3 to 5 and 8 depend on it.
- Does not clash with `docs/gym/er-diagrams.md`: it only reads module 8.
