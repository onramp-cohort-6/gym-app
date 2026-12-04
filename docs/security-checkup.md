# Phase 19 - Security checkup report

Scope: the .NET backend at the repository root (`Core.Api`, `Core.Application`, `Core.Domain`, `Core.Infrastructure`,
`Core.Test`) and the files that ship it (`.github/workflows/`). The React client was not part of this pass.
Method: the repo's `arch-audit` (20 rules), `security-audit` (focused, per phase), and a `quality-audit` /
`test-maintenance` gap scan, all read-only first; then every real finding was fixed in code with tests.

Severity is the reviewer's judgement of impact times likelihood for this starter, not a CVSS score.

## Findings

| # | Severity | Finding | Status |
|---|---|---|---|
| 1 | Medium | Any replay of a revoked refresh token revoked every session of the user. A stale tab after a logout, or a lost refresh response, signed the user out everywhere, and the breach alert fired for ordinary behaviour. | Fixed |
| 2 | Medium | The permission policy trusted the `permission` claim of the access token (up to 15 minutes old). A role that lost a permission kept using it until the token expired. | Fixed |
| 3 | Medium | The changelog is app-wide, but its write handlers only relied on the `changelog.write` permission. A workspace admin who was granted it could change what every tenant sees. | Fixed |
| 4 | Medium | One-time-code attempt counters (email verification, phone confirmation, password reset) were read-modify-write, so parallel guesses could share one counted attempt and exceed the 5-guess budget. | Fixed |
| 5 | Low-Medium | `notifications/send` (which can fan out to WhatsApp) and workspace invite-send had no rate limit beyond authentication. | Fixed |
| 6 | Low-Medium | The anonymous invite endpoints (`GET /invites/{token}`, `POST /invites/{token}/accept`) had no rate limit, so tokens could be probed at line speed. | Fixed |
| 7 | Low-Medium | `SocialLink.Link` and `Notification.Link` accepted any string, including `javascript:` and `data:` schemes, a stored-XSS vector for any client that renders them as anchors. | Fixed |
| 8 | Low | `Cache-Control: no-store` was set only under `/api/v1/auth` and `/api/v1/platform`; other per-user JSON (profile, sessions, exports) was cacheable by shared caches. | Fixed |
| 9 | Low | No HSTS header outside Development. | Fixed |
| 10 | Low | CI workflows ran with the default token permissions; the weekly `security.yml` vulnerability step could not fail because `dotnet list package --vulnerable` exits 0 even with findings. | Fixed |
| 11 | Info | Plan decision #7 (proactive new-device login alert) did not exist. | Implemented |
| 12 | Low | Login and MFA-verify wrong-attempt counters (`User.FailedLoginCount`) were read-modify-write on an `xmin`-tracked row. A burst of parallel wrong guesses could be counted once. | Fixed (19b) |
| 13 | Low | List queries without a hard cap and a few N+1 patterns in admin-only lists (arch-audit rules 12 and 13). Not security-exploitable beyond load. | Fixed: the admin lists are paged on the server (page, pageSize max 100, total count, stable order, search where a list can be long) and the named N+1s are batched; query counts are not asserted |
| 14 | Low | Push device tokens: a token registered by a second user moved ownership (last writer wins), so anyone who learned a token could redirect that device's pushes, including MFA codes. | Fixed (19b) |
| 15 | Low | Google sign-in had no `nonce` binding (the ID token was validated for signature, issuer, audience and expiry only). | Fixed (19b), client-generated nonce; not server-issued |
| 16 | Low | An MFA challenge token could be redeemed more than once within its 5-minute lifetime (the per-IP `mfa-verify` limiter and the account lockout bound abuse). | Fixed (19b) |
| 17 | Low | Consuming a one-time code after a correct guess was not a conditional update, so two parallel correct submissions could both succeed (for a password reset, two different new passwords). | Fixed (19b) |
| 18 | Low | `AllowedHosts` is `*` and `ForwardedHeaders` is opt-in with trust of any upstream; both are deployment concerns documented in the README. | Open (deployment) |

### What changed for each fixed finding

1. `RefreshToken.RevokedReason` (`RotatedOut`, `UserRevoked`, `BreachCascade`, `Deactivated`; migration
   `AddRefreshTokenRevokedReason`, nullable, null is read as `RotatedOut` so history keeps the old strict meaning).
   Every revoke path records its reason. Only a `RotatedOut` replay outside a 10-second grace window revokes every
   session and raises the `SessionBreachDetected` alert; every other replay is a plain 401.
2. `PermissionAuthorizationHandler` additionally checks the live `ICallerContextService` permission set (already loaded
   once per request, so no extra query). A caller whose context cannot be resolved is left to the handler's own 401.
3. `ChangelogGuard.RequirePlatformAdminAsync` in the five changelog write handlers (403 `Changelog.PlatformAdminOnly`).
   Reads are unchanged.
4. `TryReserveAttemptAsync` on the three code repositories: one conditional `ExecuteUpdate` spends the attempt before
   the comparison and burns the code when the cap is reached.
5. New `outbound-send` policy (per IP, 30 per 60 s, `RateLimiting:OutboundSend:*`) on `POST /notifications/send` and
   `POST /workspaces/{id}/invites`.
6. `[EnableRateLimiting("auth")]` on `InvitesController`.
7. `SafeLink.IsSafe` (http(s) or app-relative path only, no control characters) for `Notification.Link`;
   `SafeLink.IsNotScriptable` (free-form handles such as `fb.com/x` and `@name` still pass, a named scheme must be
   http or https) for social links.
8. `SecurityHeadersMiddleware` sends `no-store` for every `/api` path.
9. `UseHsts()` outside Development.
10. `permissions: contents: read` on the five CI/security workflows; the vulnerability step now fails when the report
    names a vulnerable package.
11. `NewDeviceLoginAlerter` (see below).

### Phase 19b: the findings that were left open

12. `IUserRepository.RegisterFailedLoginAsync`: one `ExecuteUpdate` adds 1 to `FailedLoginCount`, a second locks the account
    and resets the counter once it reached `User.MaxFailedLogins`. Login and MFA verify no longer count in memory. The success
    path (reset plus rehash) is unchanged and still saves the tracked, `xmin`-guarded user row.
13. The `ListLimits` ceilings are replaced by real paging: `GET /workspaces`, `/roles`, `/workspaces/{id}/members`, `/workspaces/{id}/invites`,
    `/workspaces/{id}/assignable-roles` and `/workspaces/mine/api-keys` take `page` and `pageSize` (default 50, max 100, clamped) and answer
    `{ items, page, pageSize, totalCount, totalPages }`; workspaces, roles and members also take `search`. The client lists page and search
    through `usePagedList`; pickers that need a whole list read it page by page. Remaining N+1s fixed: `UpdateUser` (one query for the
    workspaces of the user's admin memberships), `GetMySessions` and `GetMyWorkspaces` (no-tracking projections, the repository methods
    internal callers share are untouched). Honest limits: no query-count test exists, so these fixes are verified by behaviour tests only;
    in the workspaces console a column sort reorders the current page only; `apiGetUsers` still reads just the first page (50) of users, as before.
    A related addition: `POST /users/bulk-delete` (max 100 ids, the single delete's rules per id, per-id results, activity-logged).
14. A token held by another account that registered within the last 30 days (`MoveAfterIdle`) is refused, 409
    `PushDevice.TokenInUse`. The holder frees it by removing the device; after 30 days of silence it moves as before.
    Trade-off: a shared browser now needs the previous user to remove the device first.
15. `nonce` is required on `POST /auth/external/google` and `POST /account/external-logins/google`. The client generates 16
    random bytes, gives them to `google.accounts.id.initialize({ nonce })` and posts them with the ID token; the validator
    requires the token's `nonce` claim to match (constant-time). Limit: the nonce is client-generated, so it protects a token
    that leaks without its browser context (logs, referrers, another origin), not an attacker who controls the browser. A
    server-issued, single-use nonce would close that and was not built. No "absent" mode: old clients that send no nonce get 422.
16. `ConsumedMfaChallenges` (migration `AddConsumedMfaChallenges`): the challenge `jti` is inserted after the code verified and
    before anything is issued; the primary key rejects a second redemption, also a parallel one. A wrong code does not consume it.
17. `TryConsumeAsync` (conditional `ExecuteUpdate`) on the email, phone and password-reset code repositories, the MFA one-time
    code and recovery codes. Reserving a guess no longer burns the code at the cap (that made a correct last guess fail);
    a wrong last guess burns it through `BurnIfExhaustedAsync`.

### New-device login alert (decision #7)

Called by password login, MFA verify and Google sign-in just before the new session's refresh token is issued. It
compares the client family of the sign-in (user agent with digits stripped, `SessionAnomalyRule.Family`) with the
user's last 50 refresh-token rows from the last 90 days. A family never seen on the account writes a `NewDeviceLogin`
activity row (no raw address or user agent) and sends a `NewDeviceLogin` security alert through
`ISecurityAlertDispatcher` (in-app always; e-mail and SMS only when those services are active). It never refuses a
sign-in and swallows its own failures.

## Documented deviations from Plan.md

- **Grace window (checklist item 5).** The plan says the window "idempotently re-serves the already-issued pair".
  That is not possible here: only token hashes are stored, so the first call's plaintext pair cannot be reproduced.
  A replay inside the window is a plain 401 with no cascade and no alert; the newer token of the winning call is
  untouched, so its session carries on. The client-side single in-flight refresh (decision #8, first half) stays
  the primary fix.
- **New-device rule (checklist item 7).** It compares the user-agent family only, not IP plus user agent. An address
  change is the most common benign event (home, office, mobile), and address hopping inside one session is already
  the Phase 18 `NetworkHopping` signal. Device/IP binding on refresh (item 6) is therefore covered by Phase 18's
  alert-only signal and was not duplicated.

## Coverage by area

| Area | Result |
|---|---|
| arch-audit (20 rules) | No Clean Architecture, CQRS, Result, UTC, workspace-model or client-isolation violations found in the new or changed code. Existing lows listed as findings 12 and 13. |
| SQL injection | No `FromSql*`/`ExecuteSql*` call exists in `Core.Api`, `Core.Application`, `Core.Domain` or `Core.Infrastructure` (grep); every production query is EF LINQ. Test helpers use `ExecuteSqlRaw` with `{0}` parameters. Migrations hold their own static SQL. |
| Authorization coverage | Every controller action either requires sign-in or is on a pinned list; `Phase19SecurityHttpTests` fails when an action silently loses `[Authorize]`. Handler-level scope checks were re-read for support sessions, API keys, webhooks, feature switches, jobs and platform endpoints; the changelog gap (3) was the only miss. |
| Support sessions, feature registry, API keys | Re-read; per-request live checks hold (no cached grants, key row read on every request). No finding. |
| Webhooks / SSRF | Configure-time and send-time address checks, IP-pinned connect, no redirects: no finding. |
| Google sign-in | Link rules and verified-email rules hold; no `nonce` (finding 15). |
| Push devices, phone verification | Capability gates and number lock hold; attempt race fixed (4); token move semantics (14). |
| Jobs endpoints | Platform-admin only in the handler; hub requires the same. No finding. |
| Uploads and SPA hosting | `.webp`-only flat-name local mapping, hidden `wwwroot/uploads`, server paths never fall back to `index.html`, security headers parity test in place. No finding. |
| Dependencies | `security.yml` now fails on a flagged package; the NuGet scan in the build container reported no vulnerable package at the time of writing (see Verification). |

## Verification

Run in a Linux container (`mcr.microsoft.com/dotnet/sdk:11.0`, Testcontainers against the host Docker):

- `dotnet build BackendStarter.slnx`: 0 errors.
- Full suite, run once at the end (`dotnet test Core.Test`): `Passed!  - Failed: 0, Passed: 1351, Skipped: 0, Total: 1351, Duration: 4 m 2 s`.
- `dotnet ef migrations has-pending-model-changes --project Core.Infrastructure --startup-project Core.Api --no-build`: `No changes have been made to the model since the last migration.`
- `dotnet list package --vulnerable --include-transitive` on all five projects: no vulnerable packages given the current sources.

New tests (all with `/// <summary>`): `Core.Test/Phase19SecurityTests.cs`, `Core.Test/Phase19SecurityHttpTests.cs`, plus a
non-platform refusal test in `ChangelogManagementTests` and a back-dated replay in `RefreshTokenTests`.

## Verification of 19b (findings 12 to 17)

Same Linux container setup. `dotnet build BackendStarter.slnx`: 0 errors. Full suite, run once at the end:
`Passed!  - Failed: 0, Passed: 1368, Skipped: 0, Total: 1368, Duration: 23 m 28 s`.
`dotnet ef migrations has-pending-model-changes ... --no-build`: `No changes have been made to the model since the last migration.`
Client: `tsc --noEmit` clean, Prettier clean and ESLint clean on the changed files.
New tests (all with `/// <summary>`): single-use, wrong-code and parallel redemption of a challenge, parallel recovery code and
parallel emailed code, parallel wrong MFA codes and wrong passwords (counted in full, lock), parallel `TryConsumeAsync` on three
code tables, list ceilings, push take-over refused / freed / idle, nonce mismatch, missing and malformed.
Not verified: a real Google token with a nonce (Google's library and keys are not reachable in the suite; the claim check is a
small pure comparison covered through the fake), and no load test beyond the parallel unit tests above.

## Not tested / not done

- The full multi-agent `security-audit` workflow (this was the focused per-phase variant, run by one reviewer).
- A load test beyond one machine: the run below used one client IP against one container with the database on tmpfs, so
  it proves correctness under concurrency, not capacity.
- Real provider sends (Resend, Twilio, Firebase, R2) and a real Google ID token; all were exercised through the test
  doubles only.
- Dependency checks beyond the NuGet vulnerability scan. The ZAP scan below was one authenticated admin session; other roles,
  and the broken-object-level-authorization cases between two workspaces, were not scanned (the integration tests cover those).
- The React client (`Core.Client`) and the Docker, Caddy and staging deployment files.
- The new rate limits were tested for presence (invite lookup) but not tuned against real traffic; the 30 per minute
  `outbound-send` ceiling is a starting value.

## Scanner and load-test run (2026-12-04)

Local, throw-away stack: the API built in Release (Production environment, Swagger on) in a container, PostgreSQL 17 on tmpfs,
migrations applied, secrets generated for the run and never stored. Script: `scripts/loadtest/loadtest.mjs` (see its README).

**Load and concurrency: 46/46 logic checks and 14/15 limit checks after the fixes below.** The one limit check that failed compared the per-request `traceId` in 401 bodies as if it were a leak; the script now ignores it (not re-run).
- 200 valid logins at 25 in parallel, 200 notification sends, 3,628 mixed authenticated reads at 40 in parallel: no 5xx, no duplicate
  ids.
- Wrong-password bursts of 9, 10 and 30 in parallel: 9 leaves the account usable, 10 and 30 lock it (counter exact).
- One refresh token redeemed 30 times in parallel: exactly one 200; a replay after the 10 s grace window is refused and revokes every
  session; 40 sessions rotating 8 times in parallel all complete.
- One MFA challenge and one recovery code redeemed in parallel: exactly one success each.
- Rate-limit ceilings answer 429 at their configured values (auth 10/min, mfa verify 5/min, send-code 3 per 5 min, outbound-send
  30/min, API-key failure throttle 20/min, API-key use 300/min) with no 5xx.

**Found and fixed by this run**
1. `AcceptWorkspaceInviteCommand` was not atomic: parallel accepts of one link produced `General.UnhandledException` (500) and
   `Workspace.AlreadyMember` conflicts. The link is now spent with one conditional UPDATE before anything is saved (`TryClaimAsync`,
   released again if the save fails). Now: one success, every loser a clean 404 or 409, one user and one membership. Regression
   test `InviteAcceptRaceTests`.
2. The 25-active-keys-per-workspace limit could be exceeded: 40 parallel creates produced 39 keys. The check and the insert now run
   under a per-workspace advisory lock in one transaction. Now exactly 25 succeed. Regression test
   `ApiKeyTests.Parallel_creates_never_exceed_the_active_key_limit`.

**OWASP ZAP 2.17.1.** The first run (`zap-api-scan` from the OpenAPI document) imported only 3 of 183 operations and is not
counted. The valid run sent one concrete request per operation (180 requests, 182 URLs) through ZAP as an admin session and then
ran the full active scan to 100% (it stops auto-session endpoints: revoke-all, logout, deactivate, password and credentials). Result:
0 High, 0 Medium, 5 Low, 2,477 informational. The Lows are 3 private-IP disclosures (the session list shows the client address,
which is the container-network address in this setup) and 2 Unix-timestamp disclosures in the billing stub; informational items are
the user-agent fuzzer and authentication-request notices. No server error was logged during the scan.

Still open for Phase 19: the same scan as a non-admin role and as an API-key caller, a capacity test on production-like hardware,
and a decision on the private-IP and timestamp Lows (accepted as is for now).
