---
name: test-maintenance
description: Use when asked to audit, update or expand the Flutter widget and unit tests in Core.Mobile/test/ (flutter_test, Riverpod fakes): checking that existing tests still match the code, finding untested screens, states and providers, or adding coverage. Never writes a test before the user approves the proposal table. Does not cover the .NET tests (root test-maintenance) or the React client (no test suite). Triggers on: "add tests", "what tests are missing", "expand the mobile tests", "audit the tests", "cover this screen". Run proactively after a new screen or provider, together with arch-audit (quality-audit runs both).
---

# Core.Mobile test-maintenance

Run from `Core.Mobile/`. Only `fvm flutter test` / `fvm dart`. Tests live in `test/`; CI runs them only for PRs into `stage`, so run them yourself before a PR into `development`.

**Core principle:** never add a test without approval. Discovery and writing are two phases with a human gate between them.

## Modes

| Request | Mode |
|---|---|
| Names one screen, provider or file | **Single mode**: Steps 1 to 6 on it |
| "every feature", "all screens", "improve coverage" | **Multi mode**: Steps 1 to 4 for every area, one combined proposal grouped by file, one approval, then Step 5 |

## Step 1: map the code to the tests

List `lib/features/*`, `lib/app`, `lib/kit` and `test/`. For each page, provider, repository and kit widget, note which test file covers it (`grep -rln "<ClassName>" test`). Orientation only, list the folder rather than trusting a snapshot: `kit_test.dart`, `patterns_test.dart`, `theme_test.dart`, `formatting_test.dart`, `gallery_test.dart`, `app_test.dart`, plus one `<feature>_test.dart` per feature and a states and RTL sweep.

## Step 2: audit existing tests

For the files in scope, read the test and the code under test and report:
- tests that assert text, keys or flows that no longer exist (stale);
- tests that pass for the wrong reason (no `expect` on the outcome, `findsWidgets` where one widget is required);
- tests that rely on real time, ordering or leaked state between tests;
- missing `tearDown`/provider disposal, hardcoded delays, `pumpAndSettle` on a screen with an infinite animation.

## Step 3: discover missing scenarios

Per screen: every state (loading, data, empty, error and retry, coming-soon), every action (button, form validation, confirm dialog, cancel path), navigation to and from the screen (route and parameters through `AppRoutes`), English and Arabic (RTL, Western digits), 320x640 with 150% text (no overflow), large lists. Per provider: success, failure, refresh, drop on gym switch. Per repository fake: shape matches the S0.1 stub DTOs.

## Step 4: proposal table (STOP here)

```
| # | File | Test (name) | What it proves | Why it matters |
```

Group by file, mark each row `new` or `fix`, and list production-code changes any row would need (a missing `Key`, a provider not overridable). Ask: "Which rows should I write?" Wait for a clear answer. Writing before this answer is a violation.

## Step 5: write the approved tests

Conventions of this repo (follow them, do not invent new ones):
- Import `package:flutter_test/flutter_test.dart`, `package:material_ui/material_ui.dart` (never `flutter/material.dart`) and `package:gymhive/...` with package imports and single quotes. A shared pump helper builds the app with `ProviderScope(overrides: [...])`, the localization delegates and the locale under test; reuse the one in `test/` before writing another.
- Fake repositories are overridden through providers. They default to **zero latency**: a fake with real delay leaves a pending timer and fails the test. When a test needs a delay, use `tester.runAsync(() => Future<void>.delayed(...))` and then `await tester.pump()`.
- Futures that complete outside the fake-async zone are awaited with `tester.runAsync`.
- Scroll before tapping: `await tester.ensureVisible(finder)` or `scrollUntilVisible`, then `pump`.
- A destructive confirm dialog repeats the button label; target the dialog's button with `.last`. `AppTopBar` upper-cases titles: match `'TITLE'` or use `find.textContaining(..., skipOffstage: false)` accordingly.
- `kDebugMode` is true in tests: debug-only panels render. Assert on them only when that is the point.
- Run Arabic by pumping with `Locale('ar')`; assert direction with `Directionality.of(...)` and Western digits in the text.
- Name tests after the behaviour: `'shows the empty state when there are no bookings'`. One behaviour per test; no logic in tests.
- Add each new screen to the states and RTL sweep (320x640, 150% text, `en` and `ar`) instead of writing a second overflow test.
- Golden tests are **not** used in this repo today. Do not add them unless the team decides to (a new dev-dependency and baseline images need agreement); say so in the proposal if a golden would be the natural fit.
- Never put a real token, email or phone number in a test; use obvious fakes.

## Step 6: verify and report

Run the files you touched first (`fvm flutter test test/<file>_test.dart`), then the whole suite once (`fvm flutter test`), then `fvm dart format .` and `fvm flutter analyze`. Report: tests added or fixed per file, totals before and after, and every production-code change that was needed. Never change production code silently: list it and ask.

## Hard constraints

- No test before the approved proposal. No commits or pushes from this skill.
- Do not edit `lib/` except a change the user approved from the proposal.
- No new packages. No sleeping, polling or network in tests.
- Only `fvm flutter` / `fvm dart`.
