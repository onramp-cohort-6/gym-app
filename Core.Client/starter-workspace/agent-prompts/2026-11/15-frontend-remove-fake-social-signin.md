# 15 — Frontend: remove the fake Google/GitHub sign-in until Phase 17

**Repo:** `C:\workbench\projects\Starter\react-admin-starter` · **Session:** NEW session, after
step 14 (`fix/dependency-audit`) is merged into `stage`. Parallel with any backend step.
**Read first:** `CLAUDE.md` ("Feature Anatomy", "Rules"); `.claude/skills/git-chunk-commits/SKILL.md`.

## Why

This repo is the reference template for every tenant project's frontend. The sign-in page shows
"or countinue with" + **Google** and **GitHub** buttons, but there is no social login anywhere:
the backend has none (Plan.md Phase 17, not started), and
`src/infrastructure/api/OAuthServices.ts` is a placeholder that waits 500 ms and returns
`token: 'placeholder_token'` with a fake "Placeholder User". `OauthSignIn.tsx` then stores that
token, marks the session signed in and redirects into the app, where the first real API call
fails with 401. Owner decision (2026-11-02): **remove it from the sign-in page until Phase 17
builds the real flow.**

## Setup

```bash
git fetch && git switch -c fix/remove-fake-social-signin origin/stage
```

## Rules

- Allowed: `src/features/auth/SignIn/**`, `src/infrastructure/api/OAuthServices.ts`,
  `public/img/others/google.png` + `github.png` (only if nothing else uses them),
  `src/@types/auth.ts` (only the now-unused OAuth type), `src/auth/AuthContext.ts` +
  `src/auth/AuthProvider.tsx` (only the `oAuthSignIn` member, see item 2), `plan.md`, `README.md`, `CLAUDE.md`.
- Forbidden: `src/kit/`, `src/core/`, `_source/`, the sign-in form itself, forgot-password link,
  `package.json` (firebase stays for now — separate decision), `.claude/`.
- Commits: conventional, one per item, **no AI attribution of any kind** — strip anything your tool adds.
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **Remove the social sign-in UI.** Delete `SignIn/components/OauthSignIn.tsx`, its import and
   the whole "or countinue with" divider block in `SignIn.tsx`. Delete
   `src/infrastructure/api/OAuthServices.ts`. Delete the two button images if `git grep` shows no
   other use. Check the sign-up page and any other auth page for the same buttons — remove there too
   if present. Nothing in the layout should leave an empty gap.

2. **Remove the dead `oAuthSignIn` extension point** from `AuthContext`/`AuthProvider` and the
   `OauthSignInCallbackPayload` type, now that nothing calls them — Phase 17 will add the real
   flow (backend redirect + callback issuing the normal token pair), which won't use a
   client-side callback anyway. If removing it would touch anything outside the allowed files, stop
   and leave it, and say so.

3. **Plan.** In `plan.md`, add a short "Phase 17 — Social login (frontend half)" section: removed on
   2026-11-02 because the buttons were placeholders; to re-add when the backend ships
   `GET /api/v1/auth/external/{provider}` + callback — buttons redirect to that endpoint, the
   callback lands on a frontend route that completes sign-in the same way password login does
   (refresh cookie + access token), never a client-side fake token.

## Verify

```bash
npx tsc --noEmit                 # 0 errors
npm run build                    # OK
npx eslint src                   # no NEW errors vs stage baseline (8 errors / 37 warnings)
git grep -n -i "oauth\|placeholder_token\|apiGoogle\|apiGithub" -- src   # nothing left
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

Manual (or describe for the owner if you can't drive a browser): the sign-in page shows the
email/password form, "Forgot password" and "Sign up" links, and no social buttons; password sign-in
still works against the local backend.

## Report

- Per item: done / partial / skipped — commit hash — one line.
- Files deleted; anything else that referenced them.
- tsc/build/eslint results.
- Attribution grep output (must be empty).
- Deviations and open questions.
