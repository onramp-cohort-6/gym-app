# 11 — Backend: user detail follows the same visibility rule as the users list

**Repo:** `D:\Work\Projects\starter\dotnet-backend-starter` · **Session:** NEW session, **after step 06
is merged into `stage`** (agents share the main checkout; don't run two backend sessions at once).
**Plan:** `starter-workspace/docs/workspace-migration.md` §3.3, §4.1 · Decision Q3 in
`starter-workspace/SESSION_HANDOFF.md` ("Decisions already made").
**Read first:** `CLAUDE.md` ("Workspace scoping rules", "Result Pattern");
`.claude/skills/git-chunk-commits/SKILL.md`.

## Why

`GET /api/v1/users` hides, for a non-platform caller, every co-member whose role in the shared
workspace is **at or above** the caller's own role there
(`GetUsersQueryHandler`: `u.RoleLevel > (u.CallerRoleLevel ?? int.MaxValue)`).
`GET /api/v1/users/{id}` only checks that the two share a workspace, so the same hidden user can
be opened by id. The owner decided the detail endpoint must follow the list's rule.

## Setup

```bash
git fetch && git switch -c ws/user-detail-visibility origin/stage
```

## Rules

- Allowed: `Core.Application/Features/Users/Queries/GetUserById/`, `Core.Test/UserQueryTests.cs`,
  `CLAUDE.md` / `README.md` (one line each if they describe this endpoint's rule).
- Forbidden: everything else — no change to `GetUsersQueryHandler`, `UserQueryRepository`, other
  handlers, controllers, `.claude/`, `starter-workspace/`.
- Migration: **no**.
- Commits: conventional, one per item, **no AI attribution of any kind** (no `Co-Authored-By`, no
  "Generated with", no mention of Devin/Claude/AI) — strip anything your tool adds.
- Push your branch only. No merge, no PR, no push to `stage`.

## Items

1. **Apply the list's level rule in `GetUserByIdQueryHandler`.**
   For a caller who is **not** a platform admin and is **not** looking at themself:
   - keep the existing "shares an active membership" check (`Users.OutOfScope`, 403);
   - then, using the row `GetUserByIdAsync` already returns (it carries `RoleLevel` = the target's
     level in the chosen shared workspace and `CallerRoleLevel` = the caller's level in that same
     workspace), return `Error.Forbidden("Users.OutOfScope", "User is out of scope.")` (403) when
     `row.RoleLevel <= (row.CallerRoleLevel ?? int.MaxValue)` — exactly the list's condition.
   Platform admins and self-lookups are unchanged. No new query: use the row's fields.

2. **Tests** — `Core.Test/UserQueryTests.cs`. Workspace W; caller C is a plain User (level 2) in W
   with the session in W:
   - target is Admin (level 1) in W → `GetUserByIdQuery` fails with `Users.OutOfScope`;
   - target is another User (level 2) in W → fails with `Users.OutOfScope` (equal level is hidden,
     same as the list);
   - target holds a custom role at level 3 in W → succeeds;
   - C looks up themself → succeeds;
   - a platform admin looks up the level-1 Admin → succeeds.
   And one consistency test: for the same seed, the set of ids returned by `GetUsersQuery` for C
   equals the set of ids for which `GetUserByIdQuery` succeeds for C (excluding C themself).

## Verify

```bash
dotnet build
dotnet test     # all green; report counts (baseline = stage after step 06)
git log origin/stage..HEAD --format=%B | grep -i -E 'co-authored|generated with|devin|claude'   # must print nothing
```

## Report

- Per item: done / partial / skipped — commit hash — one line.
- Test counts before/after.
- Contract change: `GET /api/v1/users/{id}` now returns 403 `Users.OutOfScope` for a co-member at
  or above the caller's level in the shared workspace (non-platform callers, not self). Anything
  else changed → list it.
- Attribution grep output (must be empty).
- Manual check for the owner: as a workspace Member, open `GET /api/v1/users/{id}` for that
  workspace's Admin → 403; for yourself → 200.
- Deviations and open questions.
