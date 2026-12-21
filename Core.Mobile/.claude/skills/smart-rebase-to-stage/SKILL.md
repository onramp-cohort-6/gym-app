---
name: smart-rebase-to-stage
description: Mobile entry for rebasing a branch that touches Core.Mobile/ onto the latest stage (or, for a stacked branch, onto its parent or development). The history-rewriting procedure, its confirmation gates and its hard constraints are defined once in the root smart-rebase-to-stage skill; this skill says how to run it from mobile work and what is specific to the Flutter app: conflict rules for ARB files, router, AppScreen, pubspec.lock and generated l10n, and the Flutter verification (format, analyze, test). Use when asked to "rebase onto stage", "rebase this stack", "my PR conflicts after the parent merged" or "resolve conflicts" on a mobile branch. Never force-pushes without the final confirmation; never rebases main, stage or development.
---

# smart-rebase-to-stage (Core.Mobile entry)

Follow `.claude/skills/smart-rebase-to-stage/SKILL.md` at the repository root for Steps 0 to 5: preconditions (clean tree), fetch and preview, start the rebase, resolve commit by commit, verify, report and ask before any push. Its hard constraints apply unchanged (never plain `--force`, only `--force-with-lease` after an explicit yes, never `--no-verify`, never rewrite commit messages, never rebase `main`, `stage` or `development`). Do not duplicate it here.

## Stacked branches

Mobile work is often a **stack**: each branch and draft PR is based on the previous one, and every PR targets `development`. After a parent PR merges (with a merge commit; this repo never squashes or rebases feature PRs), the child must move onto the new base:

1. `git fetch origin`.
2. Record every branch's old tip first (`git rev-parse --short <branch>`), because `--onto` needs it.
3. Rebase the first child onto `origin/development` (`git rebase origin/development`; commits already in development are skipped as "previously applied").
4. For each following branch, in order: `git rebase --onto <new parent> <old parent tip> <branch>`.
5. Verify every branch (below) before any push, then `git push --force-with-lease` **only after the user says yes**, only for the user's own branches, and only for the branches that changed.
6. Confirm on GitHub that each PR shows no conflicts and still targets the right base. Do not merge anything.

A branch checked out in another worktree cannot be checked out twice: use a separate worktree (`git worktree add ../<name> <branch>`) and leave other sessions' checkouts alone. A fresh worktree has no generated l10n: run `fvm flutter pub get` before analyze.

## Conflict rules for Core.Mobile

| File | Rule |
|---|---|
| `lib/l10n/app_en.arb`, `app_ar.arb` | **Keep both sides' keys.** Conflicts are usually two added blocks at the end. Keep both, keep valid JSON (commas), keep the same keys in both files and the `@key` placeholder blocks. Never drop a key because it "looks unused". Check with a JSON parse after resolving. |
| `lib/app/router.dart`, `AppRoutes` | Keep both routes and both `AppRoutes` constants. A path or parameter name that exists on both sides with a different meaning is a **semantic conflict: stop and ask**. |
| `lib/app/app_screen.dart` | Keep the union of values, then delete any value whose real page now exists (CLAUDE.md). |
| `test/router_test.dart` and other shared tests | Keep both sides' cases; re-run them. |
| `lib/kit/**` | A kit conflict is its own decision: stop and ask; never resolve it silently inside a feature rebase. |
| `pubspec.yaml` | Keep both dependencies unless one side removed it on purpose. A new package still needs the team's agreement (report it). |
| `pubspec.lock` | Never hand-merge: take one side wholesale (`git checkout --theirs/--ours pubspec.lock`), run `fvm flutter pub get`, and keep the regenerated file. |
| `lib/l10n/generated/**` | Not committed; if it appears in the conflict, something is wrong: stop and ask. |
| `android/**`, `.github/workflows/mobile.yml` | Project settings: stop and ask unless the change is clearly independent. |

If a resolution encodes a product decision (which screen owns a route, which copy is right), stop and ask. Never discard one side's change silently.

## Verification (Step 4 replacement for the .NET commands)

Run from `Core.Mobile/` on **every** rebased branch, because each PR is reviewed on its own:

```bash
fvm flutter pub get
fvm dart format --output=none --set-exit-if-changed .
fvm flutter analyze
fvm flutter test
```

The rebase onto `stage` is the "once, right before merging to stage" moment for the whole suite. For a stack rebased onto `development`, run the full suite on each tip. A failure plausibly caused by a resolution is fixed inside the replayed commit (`git add` plus `git rebase --continue`, or `--edit-todo`), not as a new commit on top. Compare with the parent's own state before blaming the rebase.

Report per branch: old tip, new tip, conflicts and how each was resolved (mechanical or semantic), and the four results. Ask for the push confirmation as the root skill does.
