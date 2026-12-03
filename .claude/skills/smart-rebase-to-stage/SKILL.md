---
name: smart-rebase-to-stage
description: >
  Rebases the current branch onto the latest `stage`, resolving conflicts commit-by-commit by
  reading both sides' actual intent rather than blindly picking a merge strategy, then reports
  exactly what was auto-resolved versus what needs a human look before pushing. Use when asked to
  rebase onto stage, update a branch with stage, or fix rebase conflicts anywhere in this
  repository (backend at the root and Core.Client/; the client-only variant is the Core.Client
  smart-rebase-to-stage skill). Triggers on "smart rebase", "rebase to stage", "rebase my branch
  onto stage", "rebase everything and fix the conflicts", "bring my branch up to date with stage",
  "update my branch from stage". Edits git history; never pushes without explicit confirmation.
---

# smart-rebase-to-stage

Rewrites this branch's commit history by replaying its commits on top of the latest `stage` —
inherently a hard-to-reverse, history-rewriting operation, and if a conflict is resolved wrong, a
silent semantic bug gets baked permanently into the branch. This skill is deliberately careful at
exactly three points: not starting over a dirty tree, never silently guessing on a conflict that
encodes a real business-logic decision, and never pushing the rewritten history without a final
explicit confirmation.

**Branch model.** Only `main`, `stage` and `development` are long-lived; work branches start from
`development` and are deleted once merged (root CLAUDE.md). Rebasing `stage` or `development`
themselves is never in scope.

**Pushed branches that others review.** Work in this repo is sometimes done on branches that a
reviewer follows by commit hash. Rebasing such a branch after it was pushed
rewrites every hash under the reviewer's feet. If the branch is already on origin, say so in the
Step 1 preview and suggest merging `stage` into the branch instead (`git merge origin/stage`) —
only rebase if the user still wants it.

---

## Step 0 — Preconditions

```bash
git status --short
git rev-parse --abbrev-ref HEAD
```

- If the working tree is **not clean** (modified/staged/untracked files), stop and ask: "Stash
  these changes (`git stash push -u`) before rebasing, commit them first, or cancel?" Never rebase
  over a dirty tree — a conflict resolution could silently clobber uncommitted work with no way to
  tell the two apart afterward.
- If `HEAD` is already `stage`, `development` or `main`, stop and tell the user there's nothing to rebase onto
  itself.
- Confirm a remote `stage` branch actually exists (`git ls-remote --exit-code origin stage`). If
  it doesn't, stop and say so — don't silently substitute a different target branch.

---

## Step 1 — Fetch and preview

```bash
git fetch origin stage
git log --oneline HEAD..origin/stage   # commits you're about to rebase onto
git log --oneline origin/stage..HEAD   # your commits that will be replayed on top
git ls-remote --heads origin "$(git rev-parse --abbrev-ref HEAD)"   # already pushed?
```

Show both lists to the user:

```
Rebasing feat/jobs-engine onto origin/stage.

origin/stage has 4 new commit(s) you don't have:
  a1b2c3d feat(workspaces): resolve caller context through membership
  ...

Your branch has 6 commit(s) that will be replayed on top:
  e4f5g6h feat(workspaces): scope roles, activity, tickets and users through memberships
  ...

This branch is already on origin — rebasing rewrites hashes a reviewer may be using.
```

Ask: **"Reply yes to start the rebase, no to cancel."** Do not run Step 2 before confirmation —
rebase rewrites every one of this branch's commit hashes, and is awkward to walk back once
underway (only `git rebase --abort` mid-flight, or the reflog afterward).

---

## Step 2 — Start the rebase

```bash
git rebase origin/stage
```

If it completes with no conflicts, skip straight to Step 4.

---

## Step 3 — Resolve conflicts commit-by-commit

On a conflict, git stops mid-replay with the working tree showing conflict markers for one
specific commit. Work through it like this, repeating until no commits are left to replay:

1. `git status` — lists every conflicted file for the commit currently being replayed.
2. For each conflicted file, read the **full** conflict — both the `<<<<<<< HEAD` side (stage's
   change) and the `=======`...`>>>>>>> <commit>` side (this branch's change) — plus enough
   surrounding context (the whole file, and the commit messages on both sides when the diff alone
   doesn't make intent obvious) to understand what each side was trying to accomplish.
3. Classify the conflict before touching it:
   - **Mechanical** — formatting/whitespace, an import block reordered, a rename that happened to
     touch the same line. Resolve directly, keeping both sides' real changes.
   - **Semantic** — both sides changed the same logic, method signature, migration, or config in
     ways that don't trivially compose (e.g. both added a different field to the same response
     record, or both touched the same `if` branch for different reasons). Preserve the *intent* of
     both changes when they genuinely compose (keep both new fields, don't drop either), but
     **flag it explicitly** in the Step 5 report rather than silently picking one side. If the two
     changes are genuinely incompatible (e.g. two different rules for the same scoping check),
     stop and ask the user how to resolve that specific conflict — never guess at a business-rule
     or authorization decision.
   - **Generated / snapshot-like** — EF migration snapshots (`CoreDbContextModelSnapshot.cs`,
     `*.Designer.cs`), `postman/collection.json`, `bruno/` files generated from the controllers,
     or any lockfile (`Core.Client/package-lock.json`). Never hand-merge conflict
     markers in these. For `package-lock.json`, take stage's, then run `npm install` in `Core.Client/`
     to re-apply the branch's `package.json` changes. For the EF snapshot, take one side wholesale and then regenerate: if both
     sides added migrations, the branch's own migration usually needs to be re-created on top of
     stage's (`dotnet ef migrations remove` + `add`, always with `--project Core.Infrastructure --startup-project Core.Api`) so its Designer/snapshot match —
     tell the user before doing that. For `postman/collection.json`, take either side and re-run
     the `api-collection-sync` skill afterwards.
4. Stage the resolved file(s) explicitly: `git add <file>` — never `git add -A` or `git add .`,
   the same discipline the `git-chunk-commits` skill enforces.
5. `git rebase --continue`. If an editor opens for the commit message, leave it as-is unless the
   user asked for a change.
6. Repeat from sub-step 1 for the next conflicting commit, if any remain.

If a conflict resolution needs a judgment call you're not confident in, **stop and ask the user**
rather than guessing — conflicts inside CQRS handlers, scoping/authorization checks, EF
migrations, or validation rules encode real decisions only the user can make correctly.

---

## Step 4 — Verify before finishing

```bash
dotnet build BackendStarter.slnx
dotnet ef migrations list --project Core.Infrastructure --startup-project Core.Api
# Only if the rebase touched Core.Client/ (a rebase onto stage is the "right before merging to stage" moment):
cd Core.Client && npm ci && npm run lint && npm run build
```

Root CLAUDE.md says the full test suite runs once, right before merging to `stage`, not while
implementing. A rebase onto `stage` is that moment, so also run `dotnet test BackendStarter.slnx`
(needs Docker for Testcontainers) when the replayed commits touch backend code; if Docker is not
available, say so in the report instead of skipping silently. `dotnet test` and `dotnet ef` never
need npm. Never edit `Core.Client/src/kit` or `src/core` to make a conflict go away.

The migrations list must show one linear chain with no duplicate timestamps or orphaned
migrations. If build or tests fail in a way plausibly caused by a conflict resolution (as opposed
to a pre-existing failure — compare against `origin/stage`'s own state if unsure), fix it as part
of the rebase (amend the relevant replayed commit via `git add` + `git rebase --continue`, or
`git rebase --edit-todo` if an earlier commit needs the fix) rather than tacking on a new commit
afterward — keep every replayed commit buildable on its own.

---

## Step 5 — Report and push

```
Rebase complete: feat/jobs-engine onto origin/stage (4 new stage commits incorporated).

Conflicts resolved (3 files, 2 commits):
  ✓ Core.Application/Features/Users/Queries/GetUsers/UserResponse.cs — mechanical (both sides
    added a different field; kept both)
  ⚠ Core.Application/Common/Authorization/UserScopeAuthorizer.cs — semantic: stage added the
    platform-admin target guard; your commit made identity writes platform-admin only. Kept
    yours (it subsumes stage's guard) — please double-check this one.
  ✓ Core.Infrastructure/Persistence/Migrations/CoreDbContextModelSnapshot.cs — took stage's
    version, re-created this branch's migration on top

Build: ✓ passed. Tests: ✓ all passed (or: not run, Docker unavailable). Client lint/build: ✓. Migrations: ✓ linear.
```

Then ask: **"Reply yes to push (`git push --force-with-lease`), no to leave it local for you to
review first."** Never push without this explicit confirmation, and never use plain `--force` —
`--force-with-lease` at least refuses the push if someone else pushed to this branch meanwhile.

---

## Hard constraints

- **Never** start Step 2 over a dirty working tree — stash or commit first (Step 0).
- **Never** rebase onto anything other than `stage` without the user explicitly naming a different
  target branch.
- **Never** rebase `stage`, `development` or `main` themselves, and never push to the source starter repositories.
- **Never** resolve a semantic conflict by silently discarding one side's change — merge both
  intents when they compose, or stop and ask when they don't.
- **Never** hand-edit a generated/snapshot file's conflict markers — take one side wholesale and
  regenerate (Step 3).
- **Never** run `git rebase --continue` while a file still shows unresolved conflict markers.
- **Never** force-push with plain `--force` — always `--force-with-lease`, and only after the Step
  5 confirmation.
- **Never** skip hooks (`--no-verify`) to force a conflicted commit through.
- **Never** rewrite the content of replayed commit messages, and never add new trailer lines to
  them — a rebase preserves authorship and messages exactly.
- If the rebase goes sideways (wrong resolutions compounding, too many conflicts to safely reason
  about one at a time), prefer `git rebase --abort` and tell the user plainly rather than pushing a
  half-confident result.
