# Authentication, sessions and two-factor sign-in

How sign-in works end to end: tokens, rotation, the two-factor challenge and the ways back in when a
device is lost. The endpoint list lives in `README.md`, the architecture rules in `CLAUDE.md`; this is the
narrative.

## Tokens

- **Access token**: a JWT in the response body, `Jwt:ExpiresInMinutes` (default 15). It carries the
  user id, the session workspace (`workspace_id`), the role's `permission` claims and a session id (`sid`).
  The client keeps it in memory and sends it as `Authorization: Bearer`.
- **Refresh token**: an opaque random value in an HttpOnly, `SameSite=Strict` cookie scoped to
  `/api/v1/auth`. Only its SHA-256 hash is stored (`RefreshTokens`). JavaScript can never read it.
- **Session**: the refresh token carries a stable `SessionId` (copied forward on every rotation) and the
  session's `CurrentWorkspaceId`, so two devices of one user can sit in different workspaces.

## Rotation and reuse detection

Every `POST /auth/refresh` revokes the presented refresh token and issues a new pair. Presenting a token
that was already revoked is treated as theft: every session of that user is revoked before the request is
refused. `POST /platform/sessions/revoke-all` additionally sets a global cutoff (`TokensValidAfter`) that
rejects older access tokens at once.

## The two-factor challenge

1. `POST /auth/login` verifies the password. If the user has any MFA channel enabled and the platform
   offers it (switch on and delivery service active, see `GET /me/policy`), **no tokens are issued**. The
   response is `requiresMfa: true` with a 5-minute challenge token signed for the distinct audience
   `mfa-challenge`, so the normal bearer pipeline rejects it everywhere except the two MFA endpoints.
   Its `available_channels` and `preferred_channel` are hints for the client only; the server re-reads
   the live user on every call.
2. `POST /auth/mfa/send-code` `{ challengeToken, channel }` generates a 6-digit code (hashed, 5 minutes,
   `MfaOneTimeCodes`) and sends it through the channel's notification strategy. TOTP is refused here: its
   code is computed in the authenticator app. A per-channel cooldown and hourly cap apply.
3. `POST /auth/mfa/verify` `{ challengeToken, code, channel }` checks the code (TOTP window, or the
   dispatched one-time code, or a recovery code) and only then issues the real token pair. Wrong codes
   count against the same failure counter as wrong passwords: 10 in a row lock sign-in for 15 minutes.
   Both endpoints are rate-limited per client IP.

When the user's only method is a delivered code the client sends it automatically when the screen opens
(decision #2 in `Plan.md`); with several methods the user chooses, so no SMS is paid for by someone who
prefers their authenticator.

A user whose every enabled channel has become unusable (service off, switch off) signs in without a
challenge rather than being locked out; the platform's retire-before-off flow warns users first.

## Setting up and turning off a method

`GET /account/mfa` says which methods are on. `POST /account/mfa/enable` then behaves per channel:

| Channel | Enable | Confirm |
|---|---|---|
| Totp | returns the secret and an `otpauth://` URI (the client draws the QR code) | `POST /account/mfa/confirm` with a code from the app |
| Sms, WhatsApp | sends a code to the oldest confirmed phone number (409 `Mfa.PhoneNotConfirmed` until one is confirmed by SMS; that number is then locked while the channel is on) | `confirm` with that code |
| Email | switches on at once (needs an email address and, when required, a verified one) | none |
| Push | switches on at once (needs a registered device token) | none |

The first time any method becomes active the user gets **8 recovery codes**, shown once (from `confirm`
for Totp/Sms/WhatsApp, from `enable` for Email/Push). `POST /account/mfa/disable` and
`POST /account/mfa/recovery-codes/regenerate` need the current password or a valid code, and disabling
revokes every session and sends a security alert.

## When a device is lost

1. **Recovery codes** (fast path). Each code (10 hex characters) works once. They are accepted on the
   Totp entry of `POST /auth/mfa/verify` even if TOTP is not enabled, so a user who only has Email, SMS or
   Push can still sign in when that service is the broken part. Regenerating invalidates the old set.
2. **Self-service email reset with a delay** (built). From the sign-in challenge the user asks for a reset
   (`POST /auth/mfa/reset/request`, public, always 200). An eligible account (verified email, an MFA method on,
   not a platform admin) gets a cancel link by email at once and a security alert. Nothing changes until
   `MfaReset:DelayHours` (24 by default, clamped 24-72) has passed; the owner can cancel before that
   (`POST /auth/mfa/reset/cancel`, status at `/status`). Then the `MfaResetCompletion` job clears every MFA
   method and recovery code, revokes every session and sends an alert. One open request per user; needs the
   email service (capability `MfaResetEmail`).
3. **Platform-admin override** (last resort). `POST /platform/users/{id}/mfa/reset` resets every method
   and recovery code and revokes the target's sessions. The platform admin always may; an organisation
   admin only for ordinary members of an organisation the platform admin delegated it to
   (`Workspace.MfaResetDelegated`); a platform admin's own MFA cannot be reset through the API. It is
   logged as `MfaReset`.

## Platform switches

`AppSettings.MfaFeatureEnabled` stands MFA down for the whole app (a project flips it when ready).
Each channel has its own switch and is usable only when its delivery service is active
(`GET /platform/mfa/channels`). Switching a channel off is refused if someone would be left without a way
in, unless it is retired first.
