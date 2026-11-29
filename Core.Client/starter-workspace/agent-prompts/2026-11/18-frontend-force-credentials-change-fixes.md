# 18 — Frontend: finish the forced credentials change; undo the sign-in regressions

**Repo:** `C:\workbench\projects\Starter\react-admin-starter` · **Session:** NEW session. The owner's
feature is **uncommitted in the main checkout on `stage`** — you start from those working-tree changes.
Parallel with backend step 17 (the contract below is fixed).
**Read first:** `CLAUDE.md` ("HTTP / API Layer", "Feature Anatomy", "Rules");
`.claude/skills/git-chunk-commits/SKILL.md`.

## Before you start: `node_modules` may be broken

An earlier `npm ci` was interrupted in this folder (a leftover Vite dev server, PID 34240, held a native
module open). If `npx tsc` or `npm run build` fails with missing modules, stop that Vite process and run
`npm ci` first. If you can't stop it, say so in the report and verify in a clean copy instead:
`git worktree add --detach <short path> HEAD`, copy your changed files in, `npm ci` there.

## Why

The owner added a forced credentials change screen (`/force-change-credentials`,
`ForceChangeCredentials` feature, `must_change_credentials` claim → `user.mustChangeCredentials`,
`ProtectedRoute` redirect, `completeCredentialsChange`). Reviewed and live-tested on 2026-11-03:

- The form calls `PUT /users/me/email` then `POST /users/me/change-password`. Backend step 17 replaces
  that with **one** endpoint (contract below) so the change is atomic and can't be done with the same
  email/password.
- **Regression, unrelated to the feature:** in `AuthProvider.tsx` `signIn` now returns `message: ''`
  for every failure, so a wrong password shows **no error at all** (confirmed live: 401, blank page),
  and the "Too many attempts — please wait a minute" message for 429 is gone.
- **Regression:** `SignIn.tsx` subtitle "Please enter your credentials to sign in!" was changed to
  `text-red-500`, so it looks like an error.
- While flagged, the app still fires `GET /account/profile`, notifications and `/settings/theme` calls
  that the backend now rejects (403) — noise in the console and network log.

## Contract (from backend step 17)

`POST /api/v1/account/credentials/initial`, body `{ newEmail, currentPassword, newPassword }`:
200 empty on success · 401 `Auth.InvalidCredentials` · 409 `User.EmailTaken` · 409
`Auth.CredentialsChangeNotRequired` · 422 `Validation.Failed` with field errors, including
`Auth.EmailUnchanged` (newEmail) and `Auth.PasswordUnchanged` (newPassword).

## Setup

```bash
git status                       # expect the owner's uncommitted feature on stage
git switch -c feat/force-credentials-change   # carries the working-tree changes onto the branch
```

Do not discard the owner's changes beyond what the items say. Leave `starter-workspace/agent-prompts/*` untracked.

## Rules

- Allowed: the owner's changed files, `src/features/auth/ForceChangeCredentials/**`,
  `src/infrastructure/api/` (the API function — put it in the file that fits, e.g. `accountApi.ts`),
  `src/configs/endpoint.config.ts`, `src/features/auth/SignIn/**`, `src/auth/**`, `CLAUDE.md`, `README.md`.
- Forbidden: `src/kit/`, `src/core/`, `_source/`, `package.json`, `.claude/`.
- Commits: conventional, one per item, **no AI attribution of any kind** — strip anything your tool adds.
  The owner's own feature goes in first as its own commit (`feat(auth): force credentials change screen`),
  then one commit per item.
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **Restore sign-in errors.** In `signIn`'s catch: wrong credentials show the backend's message (or
   "Invalid email or password." if none); `TooManyRequestsError` shows the "Too many attempts — please
   wait a minute before trying again." message again; keep the owner's new `NetworkError` message
   ("Unable to connect…"); anything else falls back to a generic "Unable to sign in". The `!result`
   branch returns "Unable to sign in" again. Revert the subtitle colour in `SignIn.tsx` to `heading-text`.

2. **Use the single endpoint.** Add `apiChangeInitialCredentials` for the contract above; the form calls
   it once, then `completeCredentialsChange()`. Remove `apiChangePassword` / `myChangePassword` if nothing
   else uses them. Map 422 field errors onto the form fields (`newEmail`, `currentPassword`,
   `newPassword`), with friendly text for `Auth.EmailUnchanged` ("Choose a different email than the
   current one") and `Auth.PasswordUnchanged` ("Choose a different password than the current one");
   401/409 show in the page alert. Client-side, also reject newPassword === currentPassword before
   sending. Prefill "New email" empty (as now).

3. **No blocked calls while flagged.** While `user.mustChangeCredentials` is true, don't call
   `GET /account/profile` (`loadUserName`) or start notifications/SignalR/theme loading; start them after
   `completeCredentialsChange()`. Find where each is triggered and gate it — minimal change.

## Verify

```bash
npx tsc --noEmit                 # 0 errors
npm run build                    # OK
npx eslint src                   # no NEW errors vs stage baseline (8 errors / 37 warnings)
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

Manual against the backend branch from step 17 on a **throwaway** database (or describe for the owner
if you can't drive a browser): wrong password on sign-in → error shown; seeded admin → forced screen,
no 403s in the network log; same email or same password → field error; new email + new password →
dashboard; sign out and back in with the new credentials → straight to the dashboard.

## Report

- Per item: done / partial / skipped — commit hash — one line.
- Where profile/notifications/theme loading was gated.
- tsc/build/eslint results; what you checked manually.
- Attribution grep output (must be empty).
- Deviations and open questions.
