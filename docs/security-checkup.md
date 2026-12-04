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
| 12 | Low | Login and MFA-verify wrong-attempt counters (`User.FailedLoginCount`) are still read-modify-write on an `xmin`-tracked row. A burst of parallel wrong guesses can be counted once. | Open (see below) |
| 13 | Low | List queries without a hard cap and a few N+1 patterns remain in admin-only lists (arch-audit rules 12 and 13). Not security-exploitable beyond load. | Open |
| 14 | Low | Push device tokens: a token registered by a second user moves ownership (last writer wins). Intended for shared browsers, but worth an owner decision. | Open |
| 15 | Low | Google sign-in has no `nonce` binding (the ID token is validated for signature, issuer, audience and expiry only). | Open |
| 16 | Low | An MFA challenge token can be redeemed more than once within its 5-minute lifetime (the per-IP `mfa-verify` limiter and the account lockout bound abuse). | Open |
| 17 | Low | Consuming a one-time code after a correct guess is not a conditional update, so two parallel correct submissions can both succeed. The code is single-purpose and the outcome is idempotent, so impact is nil today. | Open |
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

## Not tested / not done

- The full multi-agent `security-audit` workflow (this was the focused per-phase variant, run by one reviewer).
- A real concurrency or load test. The attempt-reservation race is covered with 20 parallel reservations against
  PostgreSQL; the login counter race (12) and the refresh rotation race under real load are not.
- Real provider sends (Resend, Twilio, Firebase, R2) and a real Google ID token; all were exercised through the test
  doubles only.
- OWASP API Top 10 checks beyond the items above (no scanner was run), and dependency checks beyond the NuGet
  vulnerability scan.
- The React client (`Core.Client`) and the Docker, Caddy and staging deployment files.
- The new rate limits were tested for presence (invite lookup) but not tuned against real traffic; the 30 per minute
  `outbound-send` ceiling is a starting value.
