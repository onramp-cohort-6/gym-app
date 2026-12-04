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

## Signing in with a phone number

`POST /auth/login` `{ "identifier": "+961 3 123 456", "password": "..." }`. The phone number is only another way to say
*who you are*; it is not a one-time-code login. The password is still required, a second factor is still asked for
when the account has one, and the lockout, rate limit and new-device alert are the ones of email and username sign-in.

**Which numbers count.** Only a number the account has CONFIRMED with an SMS code (`PhoneNumber.IsVerified`). A confirmed
number is stored in its E.164 form (`NormalizedNumber`, for example `+9613123456`) and is **unique among confirmed numbers
across all accounts**: a partial unique index (`IX_PhoneNumbers_NormalizedNumber`, only rows that are confirmed and have a
value) enforces it, so a number identifies at most one account. Unconfirmed numbers hold no value and never match.

**How an identifier is read.** `@` means email. A leading `+` means a phone number (a `+` cannot be part of a username).
A leading `00` is read as the international prefix, but only when no username with that exact text exists (a digit-only
username such as `0015550001234` is legal and keeps winning; the phone lookup runs only after the username lookup finds
nobody). Spaces, dots, dashes and brackets are ignored. A number without a country (`03 123 456`) is never matched: the
country is not guessed. Anything else is a username.

**No account oracle.** Every failure is the same generic 401 `Auth.InvalidCredentials` ("Invalid email or password.") and
runs exactly one password-hash check against a dummy hash when there is no account: unknown number, number that is not
confirmed, malformed number, wrong password, locked account, and the platform switch being off. Logs carry the number masked
to its last four digits.

**Confirming a number someone else already confirmed** is refused with 409 `Phone.AlreadyConfirmedByAnotherAccount`. It is
checked only AFTER the right code was typed (so asking for a code says nothing about whether a number is taken, and the SMS is
sent as usual), and again by the unique index if two accounts confirm the same number at the same moment. The code is spent;
the number stays unconfirmed.

**What clears a confirmation.** Changing the number (phone-numbers endpoint, profile phone field) clears the flag, the time and
the stored value at once, so the old number stops signing in immediately. Deleting an account (`DELETE /users/{id}`) clears
its numbers' confirmation too (a deleted account must not hold a unique identifier); a restored user confirms again.

**MFA number lock (decision #12) is unchanged.** While SMS or WhatsApp MFA is on, the number it delivers to (the oldest
confirmed number) cannot be changed or removed (409 `PhoneNumber.LockedByMfa`), so nobody can swap in a number to take over
the sign-in identity of an MFA-protected account, and confirming a second number never moves the MFA number.

**Platform switch.** The feature key `phoneLogin` ("Sign in with a phone number", group Access, on by default) switches
it off for the whole platform (`PUT /platform/features/phoneLogin`). It is a platform-level feature only because the sign-in
request is anonymous. Public `GET /settings` returns `phoneLogin` so the sign-in screen words its hint accordingly. It is
deliberately NOT tied to the SMS service being active: signing in sends nothing, and numbers confirmed while the SMS
service was on keep working if it is later switched off.

**Existing data (migration `AddPhoneLogin`).** Nothing prevented two accounts from confirming the same number before this
phase, so the migration resolves duplicates before it builds the unique index (SQL in `PhoneLoginMigrationSql`, covered by
`PhoneLoginMigrationTests`): a deleted account's confirmations are cleared; every confirmed number is normalised with the
same rules as `WhatsAppAddress.TryNormalize`; of the rows sharing a value the one that keeps it is, in order, the number an
account's SMS or WhatsApp MFA delivers to, then the oldest confirmation, then the oldest row. Every other row is unconfirmed
(flag, time and value cleared) and logged as `User / PhoneUnconfirmed` with `reason` (`duplicateConfirmedNumber` or
`accountDeleted`), `last4`, and `mfaAffected` (never the number itself). Those owners simply confirm again if the number is
theirs. A confirmed number that cannot be normalised keeps its confirmation (SMS two-factor still reaches it) but holds no
value, so it cannot be a sign-in identifier. The duplicate resolution is not undone by `Down`.

Not covered: password reset and the delayed MFA reset still take an email or username (a phone number there is a different
decision), and a platform admin cannot yet see the cleared confirmations anywhere other than the activity log.

## Platform switches

`AppSettings.MfaFeatureEnabled` stands MFA down for the whole app (a project flips it when ready).
Each channel has its own switch and is usable only when its delivery service is active
(`GET /platform/mfa/channels`). Switching a channel off is refused if someone would be left without a way
in, unless it is retired first.
