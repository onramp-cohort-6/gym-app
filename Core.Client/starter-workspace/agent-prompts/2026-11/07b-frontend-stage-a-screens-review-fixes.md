# 07b — Frontend: Stage A screens, review fixes

**Repo:** `D:\Work\Projects\starter\react-admin-starter` · **Session:** SAME session as step 07.
**Plan:** `starter-workspace/docs/workspace-migration.md` §7 · Original prompt:
`starter-workspace/agent-prompts/2026-11/07-frontend-stage-a-screens.md`.

The architect reviewed `ws/fe-stage-a` at `1ab663f`. The code is good: tsc 0 errors, build passes,
no new lint issues, the access-revoked flow is clean and loop-free, the notification mappers are
right. It can't be approved yet for two reasons (items 1 and 4) plus two small fixes.

## Setup

Stay on your branch:

```bash
git fetch && git switch ws/fe-stage-a && git pull --ff-only
```

## Rules

Same as step 07. In particular: **never touch `starter-workspace/` or `.claude/`**, no AI
attribution, push your branch only, no merge, no PR.

## Items

1. **Undo the change to `starter-workspace/SESSION_HANDOFF.md`.**
   *Wrong:* commit `db5874e` removed the Q3 entry and a log line from the architect's handoff
   (probably a stale copy of the file in your working tree got committed). Workspace docs are the
   architect's; agents never change them, and merging this would silently revert them.
   *Fix:* one commit that restores the file exactly as it was at your branch's base:
   ```bash
   git checkout $(git merge-base origin/stage HEAD) -- starter-workspace/SESSION_HANDOFF.md
   git commit -m "chore(docs): restore workspace handoff to its base version"
   git diff $(git merge-base origin/stage HEAD) HEAD --stat -- starter-workspace   # must print nothing
   ```

2. **Edit form: switching the workspace should show the user's current role there.**
   `src/features/users/form/sections/RoleWorkspaceSection.tsx`, `src/features/users/edit/hooks/`.
   *Wrong:* changing the workspace select clears the role, so the platform admin can't see what
   the user currently is in that workspace and must re-pick a role even to keep it.
   *Fix:* `apiGetUserWorkspaces(id)` already returns `roleId` per membership. When the workspace
   changes, set the role field to that membership's `roleId` (once the assignable roles for that
   workspace have loaded). Saving without touching the role then sends no membership change (your
   existing `membershipChange` check already handles that, since it compares against the loaded
   values — make sure it compares against the selected membership's role, not the one from
   `GET /users/{id}`).

3. **Access-revoked toast is suppressed forever after the first time for the same move.**
   `src/infrastructure/http/client/ApiClient/index.ts` (`lastRevokedTransition`).
   *Wrong:* the A→B key is never cleared, so if the same user is later re-added to A, switches
   back, and is removed again, no toast appears.
   *Fix:* clear `lastRevokedTransition` after a short window (e.g. 5 seconds) or when the next
   refresh settles — the goal is only to de-duplicate the burst of concurrent 401s from one
   revocation.

4. **Run the manual checks from step 07 and report what you saw.** They're part of "Verify" and
   can't be skipped. Start the backend on `stage`:
   ```bash
   git -C ../dotnet-backend-starter fetch origin
   git -C ../dotnet-backend-starter worktree add --detach ../dotnet-backend-07b origin/stage
   ```
   then in `../dotnet-backend-07b`: `dotnet ef migrations list --project Core.Infrastructure --startup-project Core.Api`
   (report pending migrations; **do not** apply migrations to the shared dev DB `starter-db` —
   if any are pending, point that worktree at a fresh database via
   `ConnectionStrings__CoreDb=...Database=starter_fe07b...`, run `dotnet ef database update` there,
   and drop it at the end), then `dotnet run --project Core.Api`. Frontend: `npm run dev`.
   Do checks 1–4 from step 07 (two browsers for check 3). Use the in-app browser or any browser;
   API-level checks through the Vite proxy are acceptable for check 3 only if a second browser
   isn't available — say which you used. Stop the servers you started and remove the
   `../dotnet-backend-07b` worktree (and the scratch DB if created) at the end.

## Verify

```bash
npx tsc --noEmit -p tsconfig.json
npm run build
npx eslint $(git diff --name-only origin/stage...HEAD -- '*.ts' '*.tsx')
git diff $(git merge-base origin/stage HEAD) HEAD --stat -- starter-workspace .claude   # must print nothing
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

## Report

- Per item: done / partial / skipped — commit hash — one line.
- Verify output (tsc, build, eslint counts, the two greps).
- Manual checks 1–4: steps taken and what you saw (screens, toasts, error messages, HTTP codes),
  which browser setup, which database.
- Deviations and open questions.
