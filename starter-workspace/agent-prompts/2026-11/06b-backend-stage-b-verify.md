# 06b — Backend: Stage B, finish the verify steps

**Repo:** `D:\Work\Projects\starter\dotnet-backend-starter` · **Session:** NEW session (no code
changes, no commits — it produces a report only).
**Plan:** `starter-workspace/docs/workspace-migration.md` §5 · Original prompt:
`starter-workspace/agent-prompts/2026-11/06-backend-stage-b-drop-tree.md`.

The architect reviewed `ws/stage-b` at `7181304`. The code is approved: every item matches the
prompt, the greps are clean, no attribution, 434/434 tests in a clean worktree, and a trial merge
with current `stage` (step 11) merges without conflicts and passes 440/440. The migration's `Down`
SQL (generated with `dotnet ef migrations script`) is correct.

Two verify steps from step 06 have no recorded output, so it can't be approved yet. **No code
changes in this step: no commits, nothing to push.**

## Setup

Work in a separate worktree, never in the main checkout:

```bash
git -C D:/Work/Projects/starter/dotnet-backend-starter fetch origin
git -C D:/Work/Projects/starter/dotnet-backend-starter worktree add --detach D:/Work/Projects/starter/dotnet-backend-06b origin/ws/stage-b
```

## Rules

- **Never** run `dotnet ef database update` against the shared dev DB `starter-db`. Use only the
  scratch database below.
- Don't touch `.claude/`, `starter-workspace/`, or any branch. Don't kill processes you didn't
  start.

## Items

1. **Scratch round-trip of `RemoveTenantHierarchy`.** In `D:/Work/Projects/starter/dotnet-backend-06b`,
   set `ConnectionStrings__CoreDb` to the dev connection string with `Database=starter_06b`, then,
   with `--project Core.Infrastructure --startup-project Core.Api` on each:
   1. `dotnet ef database update` (creates the database, applies everything)
   2. `dotnet ef database update DropLegacyUserRoleAndTenantColumns` (runs `Down`)
   3. `dotnet ef database update` (runs `Up` again)
   After step 2, check with `psql` that `"Tenants"."ParentTenantId"` exists and the permission
   row `…0601` is back; after step 3, check that both are gone. Then drop `starter_06b`.

2. **arch-audit.** Run the `arch-audit` skill on the files changed by
   `git diff --name-only origin/stage...origin/ws/stage-b -- 'Core.*'`. Rules 17–18 must pass;
   report any finding on those files.

3. **Remove the stray migration files from the main checkout.** The step-06 report confirmed `ProbeDiff` was never
   applied and `RemoveTenantHierarchy` there is an old draft. In
   `D:/Work/Projects/starter/dotnet-backend-starter`, first run
   `git status --porcelain -- Core.Infrastructure/Persistence/Migrations` and confirm the only
   entries are the four untracked (`??`) files
   `20261101131521_RemoveTenantHierarchy.cs`/`.Designer.cs` and
   `20261101131801_ProbeDiff.cs`/`.Designer.cs`. If so, delete exactly those four. If anything else
   shows up, stop and report it instead.

4. **Clean up:** remove the `dotnet-backend-06b` worktree.

## Report

- Item 1: the last lines of each of the three `database update` runs, the two `psql` checks, and
  "scratch DB dropped: yes/no".
- Item 2: the arch-audit result for Rules 17–18 (and anything else it flags on these files).
- Item 3: the `git status` output before deleting and after.
- Item 4: `git worktree list` output.
