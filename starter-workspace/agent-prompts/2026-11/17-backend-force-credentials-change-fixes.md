# 17 — Backend: finish the forced credentials change (close the same-credentials loophole)

**Repo:** `C:\workbench\projects\Starter\dotnet-backend-starter` · **Session:** NEW session. The
owner's feature is **uncommitted in the main checkout on `stage`** — you start from those working-tree
changes, not from a clean branch. Parallel with frontend step 18 (the contract below is fixed).
**Read first:** `CLAUDE.md` ("CQRS", "Result Pattern", "Authentication & Authorization");
`.claude/skills/git-chunk-commits/SKILL.md`.

## Why

The owner added a forced credentials change for the seeded admin (`User.MustChangeCredentials`,
`CredentialsChangeEnforcementBehavior`, `IAllowDuringCredentialsChange`, migration
`AddMustChangeCredentials`, flag set by `DatabaseSeeder`). Reviewed and live-tested on 2026-11-03:
the server-side block works, but **the flag can be cleared without changing anything** — submitting
`admin@example.com` + `Admin@1234` as the "new" email and password succeeds:

- `ChangePasswordCommandHandler` / `UpdateMySecurityCommandHandler` never check that the new
  password differs from the current one, and both clear the flag.
- The email is not enforced at all: the flag clears on the password change alone, and
  `ChangeEmailCommandHandler` was changed to accept re-submitting the same email as a no-op.
- No tests cover the feature. The SignalR hub still connects while flagged (negotiate 200).

Owner requirement: the seeded account must change **both** its email (the username) **and** its
password before it can do anything else.

## Setup

```bash
git status                       # expect the owner's uncommitted feature on stage
git switch -c feat/force-credentials-change   # carries the working-tree changes onto the branch
```

Do not discard or rewrite the owner's changes beyond what the items below say. Leave
`starter-workspace/agent-prompts/*` untracked.

## Contract (frontend step 18 builds against exactly this)

`POST /api/v1/account/credentials/initial` — authenticated, body
`{ "newEmail": string, "currentPassword": string, "newPassword": string }`:
- 200, empty body — email and password both changed, flag cleared, in one save.
- 401 `Auth.InvalidCredentials` — current password wrong.
- 409 `User.EmailTaken` — another user has `newEmail`.
- 409 `Auth.CredentialsChangeNotRequired` — caller isn't flagged.
- 422 `Validation.Failed` — field errors: password policy (same rules as `ChangePasswordCommandValidator`),
  email format, plus `Auth.EmailUnchanged` on `newEmail` when it equals the current email
  (case-insensitive) and `Auth.PasswordUnchanged` on `newPassword` when it equals the current password.

## Rules

- Allowed: `Core.Application/Features/Account/**` (new command folder), the owner's changed files,
  `Core.Api/Controllers/Account*Controller.cs` (add the route to the most fitting existing one),
  `Core.Api/Hubs/**` (or wherever the notifications hub lives), `Core.Test/**`, `CLAUDE.md`, `README.md`,
  `bruno/**`, `postman/**`.
- Forbidden: the migration's schema part, other features, `.claude/`, `starter-workspace/`
  (except this file's report), `Plan.md`.
- Migration: **no new migration.**
- Commits: conventional, one per item, **no AI attribution of any kind** — strip anything your tool adds.
  The owner's own feature goes in first as its own commit (`feat(auth): force credentials change for the
  seeded admin`), then one commit per item below.
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **One command that does the whole change.** `ChangeInitialCredentialsCommand(NewEmail,
   CurrentPassword, NewPassword)` + validator + handler, implementing the contract above in a single
   `SaveChangesAsync`: verify the current password, reject unchanged email/password, check email
   uniqueness, set email + password hash, clear `MustChangeCredentials`, log an activity entry. Mark
   it `IAllowDuringCredentialsChange`. Whatever the existing `ChangeEmail` does on an email change
   (reset `EmailVerified`, security alert, etc.) — do the same here, and say what that was.

2. **Only that command clears the flag.**
   - Remove `IAllowDuringCredentialsChange` from `ChangeEmailCommand`, `ChangePasswordCommand` and
     `UpdateMySecurityCommand`, and remove `user.MustChangeCredentials = false` from their handlers.
     The allow-list becomes: the new command, `RefreshCommand`, `LogoutCommand`.
   - Revert the "same email is a no-op" block in `ChangeEmailCommandHandler` — it only existed for
     the two-step replay, which is gone.
   - Separately (applies to every user): `ChangePassword` and `UpdateMySecurity` reject a new password
     equal to the current one with a validation error `Auth.PasswordUnchanged`.

3. **Block the notifications hub while flagged.** In the hub's connect path, refuse the connection when
   the caller's `MustChangeCredentials` is true (read from the DB, like the pipeline behaviour), so a
   flagged session gets nothing but the allow-listed calls.

4. **Tests.** At least:
   - flagged user: any normal command/query → 403 `Auth.CredentialsChangeRequired`; refresh and logout work;
   - the new command: unchanged email → 422; unchanged password → 422; wrong current password → 401;
     email of another user → 409; caller not flagged → 409; success → email + password changed, flag
     cleared, and the next normal request succeeds;
   - `ChangePassword` / `UpdateMySecurity` while flagged → 403; with new = current (unflagged) → 422;
   - `DatabaseSeeder` creates the first platform admin with the flag set;
   - hub connection refused while flagged (or explain why that can't be tested and how you checked it).

5. **Docs + collections.** CLAUDE.md / README: the flag, the allow-list, the endpoint, the error codes, and
   that the seeded admin must change both email and password. Add the endpoint to Bruno and Postman.

## Verify

```bash
dotnet build
dotnet test                      # all green; report counts (baseline 480)
dotnet ef migrations has-pending-model-changes --project Core.Infrastructure --startup-project Core.Api   # no changes
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

Manual, on a **throwaway** database only (never `starter-db` or another project's DB): log in as the
seeded admin → every normal call 403; the new endpoint with the same email or same password → 422;
with a new email + new password → 200; refresh → token has no `must_change_credentials`; normal calls 200.

## Report

- Per item: done / partial / skipped — commit hash — one line.
- What an email change triggers (EmailVerified reset, alerts) and how the new command handles it.
- Test counts before/after.
- **Note for tenant projects:** the migration's SQL flags admin `…0100` in every existing database,
  even one whose admin already set a real password — say how a tenant port (e.g. PMS production)
  should handle that.
- Attribution grep output (must be empty).
- Deviations and open questions.
