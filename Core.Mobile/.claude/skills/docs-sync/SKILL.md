---
name: docs-sync
description: Updates Core.Mobile/README.md and Core.Mobile/CLAUDE.md (the Flutter app docs only; backend docs in docs/backend/, the client docs and the root README/CLAUDE.md belong to their own docs-sync skills) so they match the current mobile code. Edits documentation only, after the user approves the section list. Run after a new feature or screen, a router or kit change, a new package, a new command or CI step, or a change of rule. Triggers on "update the mobile docs", "sync the mobile readme", "update Core.Mobile CLAUDE.md", "docs are out of date". Never edits code, ARB files, the design docs under docs/design/, or other skills.
---

# Core.Mobile docs-sync

Run from the repository root or `Core.Mobile/`; paths are written from the root. Edits documentation only. Never invent a fact: every sentence you write is checked against the code, `pubspec.yaml`, the workflow or a command you ran.

## Step 1: understand what changed

`git diff --name-only origin/development...HEAD -- Core.Mobile .github/workflows/mobile.yml` and `git log --oneline origin/development..HEAD -- Core.Mobile`. Group the changes: new screens and routes (`lib/app/router.dart`, `AppRoutes`, `AppScreen`), kit widgets (`lib/kit/`), providers and repositories, l10n, packages (`pubspec.yaml`), Android settings (`android/`), CI, rules.

## Step 2: read the source of truth

Read, do not trust the docs: `pubspec.yaml`, `.fvmrc`, `analysis_options.yaml`, `l10n.yaml`, `lib/app/router.dart`, `lib/app/app_screen.dart` (if present), `lib/kit/kit.dart` and `lib/kit/README.md`, the folder listing of `lib/features/`, `.github/workflows/mobile.yml`, and the two ARB files for key counts. Design inputs are `docs/design/SCREEN_MAP.md`, `IMPLEMENTATION_NOTES.md` and `docs/gym/er-diagrams.md`: link to them, never copy them.

## Step 3: identify the updates

Compare each doc section with what you read and list the stale ones.

**`Core.Mobile/README.md`:** what the app does today (honest status: which screens are real, which are placeholders, whether it calls the API or runs on fake repositories), set-up steps (fvm, Android SDK, licenses, `pub get`), run and build commands, the list of tabs, the folder map, testing and CI notes, where the rules live.

**`Core.Mobile/CLAUDE.md`:** the commands table, the structure tree, the feature anatomy, "Adding a screen" steps, and the Rules list (style, fonts, brand color, widgets, text, numbers, direction, safe areas, accessibility, state, data, unbuilt features, gyms, packages), plus the "Before opening a PR to development" section. Keep it short and imperative. A rule changes only when the user changed the rule, never because the code drifted: if the code and a rule disagree, report it as a violation, do not rewrite the rule.

**Never in scope:** root `CLAUDE.md`, `Core.Client/*`, `docs/backend/*`, `docs/design/*`, `docs/gym/*`, the skills, `lib/kit/README.md` (it belongs to kit PRs).

## Step 4: propose, then apply

Show a table: file, section, what is stale, the new text in one line. Wait for approval. Then apply with the smallest edits that fix the facts; keep the file's tone (short, imperative, no marketing), keep tables as tables, keep commands in `bash` blocks, and use only `fvm flutter` / `fvm dart`.

General rules:
- No dates, no "currently" or "recently". State the fact.
- Never put a key, token, password, personal data or machine-specific path in a doc.
- Commands in the docs must be runnable as written; run the cheap ones (`fvm flutter --version`, `fvm dart format --output=none .`) to prove it.
- Links are relative and must resolve (`ls` the target).

## Step 5: report

```
## docs-sync: Core.Mobile
Updated: README.md (sections), CLAUDE.md (sections)
Verified against: <files and commands>
Left alone and why: <sections already correct>
Rule/code conflicts found (not edited): <list>
```

## Hard constraints

- Documentation only; never edit `lib/`, ARB files, tests, workflows or other skills.
- No new rules invented: a new rule needs the user's words.
- Never commit or push from here (use `git-chunk-commits`, scope `docs(mobile)`).
- Only `fvm flutter` / `fvm dart`.
