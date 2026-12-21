---
name: git-chunk-commits
description: Groups changes under Core.Mobile/ (the Flutter member app) into logical commits and executes them one by one with Conventional Commit messages (scope mobile), explicit-path staging and no AI attribution. Use when the user asks to "commit", "split into commits", "chunk the changes" or "create commits" for mobile work. Never pushes (pushing needs the owner's approval). For backend, client or whole-repository changes use the git-chunk-commits skills in .claude/skills (root) or Core.Client/.claude/skills; if a change set spans several parts, commit each part separately.
---

# Core.Mobile git-chunk-commits

Scope: `Core.Mobile/`. The git root is two levels above this skill, so every staged path is written from the repository root (`Core.Mobile/lib/...`).

## Step 1: git state

`git status --short`. If nothing is staged, list the changed files and ask which to include: you stage **explicit paths only**. `git add -A` and `git add .` are forbidden here (root CLAUDE.md), and the tree may hold another session's edits or untracked `docs/tmp/`. Never stage `docs/tmp/`, `build/`, `.dart_tool/`, `lib/l10n/generated/`, `android/local.properties`, key files or anything that looks like a secret. Stop if git is not initialized.

Never switch branches with uncommitted changes. On `main`, `stage` or `development` stop: work happens on a task branch from `development`.

## Step 2: analyse

`git diff --cached` and `git diff`. For each file note the layer and the area:
- layers: `app` (router, shell, locale), `kit` (theme, widgets), `features/<name>`, `l10n`, `gallery`, `test`, `android`, `deps` (`pubspec.yaml`, `pubspec.lock`), `ci` (`.github/workflows/mobile.yml`), `docs`, `skills`.
- areas: the folder name under `lib/features/` (`home`, `chats`, `check_in`, `explore`, `profile`, ...), or cross-cutting.

## Step 3: group

**Same commit:** a screen's page, providers, models, sections, its ARB keys (both `app_en.arb` and `app_ar.arb`), its route entry in `lib/app/router.dart` and its test, when they land together as the first working version of that screen. A bug fix with its regression test. A kit widget with its gallery entry and test.

**Separate commits:**
- different feature areas;
- a **kit change** is its own commit (and its own PR, see Core.Mobile/CLAUDE.md);
- router or `AppScreen` changes that land after the screen's files are already committed;
- `pubspec.yaml`/`pubspec.lock` (own `chore(mobile):` or `build(mobile):`, only with the change that needs it; a new package needs the team's agreement);
- `android/` changes, CI (`mobile.yml`) and project settings: their own commits, never mixed with feature code;
- tests only added for existing code: `test(mobile):`;
- docs and skills (`docs(mobile):`, `chore(mobile):`);
- anything outside `Core.Mobile/` belongs to another skill's commit.

Never split ARB keys from the code that uses them (analyze fails in between), and never split `app_en.arb` from `app_ar.arb`. Keep every commit analyzable: `fvm flutter analyze` must pass at each one.

## Step 4: messages

Conventional Commits 1.0.0: `<type>(<scope>)!: <short description>`, imperative, lower case, no trailing period, about 72 characters.
- Scope is `mobile` or a narrower one (`mobile-kit`, `mobile-l10n`) only if the repo already uses it; check `git log --oneline -30` and match. Existing history uses `feat(mobile): ...`, `fix(mobile): ...`, `test(mobile): ...`.
- Types: `feat` (a user-visible screen or behaviour), `fix`, `perf`, `refactor`, `style` (formatting), `test`, `docs`, `chore`, `build`, `ci`.
- A body only when the why is not obvious; a `BREAKING CHANGE:` footer only for a contract break.
- **No AI attribution lines**: no `Co-Authored-By`, no "Generated with", nothing naming a tool or assistant, in the message or trailers.

## Step 5: show the plan, then commit

Show a table: commit number, message, files. Wait for a yes (or edits). Then for each group: `git add <explicit paths>`, `git commit -m "..."` (no `--no-verify`), and report the short hash. After the last commit run `git status --short` and `git log --oneline origin/development..HEAD`; anything left is reported, not swept in.

Before the first commit of a feature, remind the user of the checks in `Core.Mobile/CLAUDE.md` ("Before opening a PR to development"). Run `fvm dart format .` and `fvm flutter analyze` only if the user asks; formatting changes are their own `style(mobile):` commit when they touch files outside the change.

## Hard constraints

- Never push, never create or delete a branch, never force anything: ask the owner first.
- Never `git add -A`, `git add .`, `git commit -a`, or `--no-verify`.
- Never commit secrets, signing files, build outputs, or `docs/tmp/`.
- Never amend or rebase a commit that is already pushed.
- Only `fvm flutter` / `fvm dart` for any check.
