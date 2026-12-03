---
name: smart-rebase-to-stage
description: >
  Rebases the current branch onto the latest `stage`, resolving conflicts commit-by-commit by
  reading both sides' actual intent rather than blindly picking a merge strategy, then reports
  exactly what was auto-resolved versus what needs a human look before pushing. Use when asked to
  rebase onto stage, update a branch with stage, or fix rebase conflicts when the work is in the
  React client (Core.Client/). The git history is shared with the backend, so the rebase itself is
  repository-wide; this variant only adds the client conflict rules and the client verification
  (tsc, build, lint). For backend conflicts (EF migrations, handlers) or a mixed branch use the
  smart-rebase-to-stage skill in the repository root .claude/skills as well. Triggers on "smart
  rebase", "rebase to stage", "rebase my branch onto stage", "rebase everything and fix the
  conflicts", "bring my branch up to date with stage", "update my branch from stage". Edits git
  history; never pushes without explicit confirmation.
---

# smart-rebase-to-stage

Rewrites this branch's commit history by replaying its commits on top of the latest `stage` —
inherently a hard-to-reverse, history-rewriting operation, and if a conflict is resolved wrong, a
silent semantic bug gets baked permanently into the branch. This skill is deliberately careful at
exactly three points: not starting over a dirty tree, never silently guessing on a conflict that
encodes a real business-logic decision, and never pushing the rewritten history without a final
explicit confirmation.

**Branch model.** Only `main`, `stage` and `development` are long-lived; work branches start from
`development` and are deleted once merged (root CLAUDE.md). Rebasing `stage`, `development` or
`main` themselves is never in scope.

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
- If `HEAD` is already `stage` (or `main`), stop and tell the user there's nothing to rebase onto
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
  a1b2c3d feat(auth): grant super_admin from platform_admin claim or role_level 0
  ...

Your branch has 6 commit(s) that will be replayed on top:
  e4f5g6h refactor(users): move the members table to the workspace drawer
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
     ways that don't trivially compose (e.g. both added a different field to the same interface,
     or both changed the same hook's effect for different reasons). Preserve the *intent* of
     both changes when they genuinely compose (keep both new fields, don't drop either), but
     **flag it explicitly** in the Step 5 report rather than silently picking one side. If the two
     changes are genuinely incompatible (e.g. two different authority rules for the same route),
     stop and ask the user how to resolve that specific conflict — never guess at a UI-behaviour
     or authorization decision.
   - **Generated / lockfile** — `package-lock.json`. Never hand-merge its conflict markers: take
     stage's version, then run `npm install` (in `Core.Client/`) so the lockfile is regenerated from
     the merged `package.json`, and stage the result.
   - **Vendored, never edited** — `src/kit/` and `src/core/`. A conflict there means the branch
     touched files nobody may modify: take stage's side wholesale and tell the user.
   - **Shared with the backend** — `nginx/security-headers.inc` is mirrored by the backend's
     `SecurityHeadersMiddleware`; if it conflicts, flag it and say the backend side must be checked.
4. Stage the resolved file(s) explicitly: `git add <file>` — never `git add -A` or `git add .`,
   the same discipline the `git-chunk-commits` skill enforces.
5. `git rebase --continue`. If an editor opens for the commit message, leave it as-is unless the
   user asked for a change.
6. Repeat from sub-step 1 for the next conflicting commit, if any remain.

If a conflict resolution needs a judgment call you're not confident in, **stop and ask the user**
rather than guessing — conflicts in feature hooks, route `authority` gating, the API layer's
wire-name mappers, or form validation encode real decisions only the user can make correctly.

---

## Step 4 — Verify before finishing

```bash
cd Core.Client
npx tsc --noEmit
npm run build
npx eslint <files touched by the rebase>
```

The client has no test suite and `npm run build` (vite) does not type-check, so `tsc --noEmit`
is the real safety net here. Only compare the files the rebase touched against `origin/stage` for lint (`npm run lint` is clean on
`stage`; report new findings only). If the type-check or build fails in a way plausibly caused by a conflict resolution (as opposed
to a pre-existing failure — compare against `origin/stage`'s own state if unsure), fix it as part
of the rebase (amend the relevant replayed commit via `git add` + `git rebase --continue`, or
`git rebase --edit-todo` if an earlier commit needs the fix) rather than tacking on a new commit
afterward — keep every replayed commit buildable on its own.

---

## Step 5 — Report and push

```
Rebase complete: feat/jobs-engine onto origin/stage (4 new stage commits incorporated).

Conflicts resolved (3 files, 2 commits):
  ✓ src/domain/interfaces/IUser.ts — mechanical (both sides added a different field; kept both)
  ⚠ src/features/users/sections/UsersTableSection/index.tsx — semantic: stage changed the
    platform-admin delete guard; your commit changed the workspace label in the same row
    renderer. Applied your rename on top of stage's guard — please double-check this one.
  ✓ package-lock.json — took stage's version, regenerated with npm install

tsc: ✓ clean. Build: ✓ passed. Lint on touched files: ✓ no new issues.
```

If the branch also changes the backend, the root skill's Step 4 (`dotnet build BackendStarter.slnx`, migrations list; the full `dotnet test` once before merging to `stage`) applies too.

Then ask: **"Reply yes to push (`git push --force-with-lease`), no to leave it local for you to
review first."** Never push without this explicit confirmation, and never use plain `--force` —
`--force-with-lease` at least refuses the push if someone else pushed to this branch meanwhile.

---

## Hard constraints

- **Never** start Step 2 over a dirty working tree — stash or commit first (Step 0).
- **Never** rebase onto anything other than `stage` without the user explicitly naming a different
  target branch.
- **Never** rebase `stage`, `development` or `main` themselves.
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
