---
name: quality-audit
description: The post-feature quality gate for the Flutter member app in Core.Mobile/, as one entry point. Runs format, analyze and tests, then arch-audit, then its own checks (l10n en and ar complete, RTL, loading/empty/error states, accessibility, performance basics), then hands off to test-maintenance when tests are missing. Use before opening a PR to development, after a new screen or feature, or when asked to "run the quality gate", "check quality", "is this screen done" or "audit the mobile app". Does NOT cover security (security-audit), the .NET backend or the React client (their own quality gates). Read-only until the user approves fixes.
---

# Core.Mobile quality-audit

Run from `Core.Mobile/`. Only `fvm flutter` / `fvm dart`. Read-only: it reports; fixes happen only after the user approves them.

## Targeted vs full

- **Targeted** (default before a PR): the files changed against `development`: `git diff --name-only origin/development...HEAD -- Core.Mobile`. Q1 to Q3 always run on the whole app (they are cheap); Q4 to Q8 look at the screens in the diff.
- **Full:** every screen under `lib/features/` and `lib/app/`.

## Order

| Step | What | How |
|---|---|---|
| Q1 | Format, analyze, tests | `fvm dart format --output=none --set-exit-if-changed .`, `fvm flutter analyze`, `fvm flutter test`. Run the tests of the changed features first, the whole suite once at the end. All three must be clean. |
| A | Architecture | Run the `arch-audit` skill (`Core.Mobile/.claude/skills/arch-audit/SKILL.md`) in the same mode; paste its verdict. |
| Q2 to Q8 | This skill's own checks | below |
| B | Tests | If a changed screen or provider has no test, or a test no longer matches the code, hand off to `test-maintenance` (proposal first, nothing written before approval). |

Security is separate: run `security-audit` when the PR touches auth, storage, deep links, permissions, network or the AndroidManifest.

## Q2: l10n is complete in English and Arabic

- `lib/l10n/app_en.arb` (template) and `lib/l10n/app_ar.arb` have exactly the same keys, minus the `@@locale` and `@key` metadata entries. List them: `grep -oE '^  "[A-Za-z0-9_]+"' lib/l10n/app_en.arb | sort > /tmp/en.keys` and the same for `app_ar.arb`, then `diff`. Use the scratchpad, not the repository.
- Every placeholder `{name}` in the English string appears in the Arabic one, and the English key has an `@key` block declaring it with a type. Plural and select messages exist in both languages (Arabic has more plural forms: `zero`, `one`, `two`, `few`, `many`, `other` when the count is shown).
- No English text left in `app_ar.arb` (value equals the English value and contains Latin letters other than a brand or unit), no empty value.
- Generated code is current: `fvm flutter gen-l10n` or `fvm flutter pub get` succeeds without warnings about untranslated messages.
- New text added by the diff: `git diff origin/development...HEAD -- Core.Mobile/lib/l10n/app_en.arb` and check each added key has an Arabic twin.

## Q3: RTL

- Layout is direction-safe (arch-audit Rule 7 covers the grep; here, read the screens).
- Icons that show direction (back, forward, chevrons, send, progress arrows) mirror in RTL: use `Icons.adaptive` or the kit's directional icons, or wrap in a `Directionality` check; a hardcoded arrow glyph in text is a violation.
- Text that mixes Arabic and numbers or Latin names does not break alignment; numbers are Western digits in both languages.
- Check by test, not by eye alone: a widget test pumped with `Locale('ar')` and `Directionality.rtl` finds overflows. `test/` should hold a sweep like the states and RTL pass (`states_rtl_pass_test.dart` when present) that pumps every built screen at a small size (320x640) with 150% text in `en` and `ar`; a new screen must be added to it.

## Q4: loading, empty and error states

Every screen that loads data handles all of: loading (a skeleton in the content's shape, or `AppStateView.loading`), empty (`AppStateView.empty` with an action when there is one), error (`AppStateView.error` with `onRetry` that invalidates the provider), and, where it applies, offline and no-access (`AppStateView.offline`, `.permissionDenied`). A screen whose backend is not built shows `AppStateView.comingSoon` and makes no request.

- **Grep:** `grep -rnE "AsyncValue|\.when\(|switch \(ref\.watch" lib/features` then confirm each page covers `AsyncData`, `AsyncError` and loading; `grep -rn "\.value!" lib` (force unwrap on a provider value) is a violation.
- A button that starts an action shows `isLoading` and cannot be double-tapped; a failed action shows `showAppSnackBar` or `AppBanner` with a retry, never a silent failure.

## Q5: accessibility

- Touch targets are at least 48dp: `grep -rnE "(width|height|minimumSize|size): (([0-9]|[1-3][0-9]|4[0-7])(\.[0-9]+)?)[,)]" lib/features` near `GestureDetector`, `InkWell`, icons; raw `GestureDetector(onTap:` on small content is a violation.
- Every icon-only button has a label (`AppIconButton` requires one; a raw `Icon` inside `InkWell` needs `Semantics(label: ...)` from `AppLocalizations`, never a literal).
- Meaning is never carried by color alone: a status shows text or an icon with `AppStatusBadge`.
- No clipped text at large sizes: no fixed heights around text, `maxLines` with `overflow` only where truncation is acceptable, rows that can overflow use `Wrap` or `Flexible`. The 150% text sweep (Q3) is the proof.
- Semantics: headings, `Semantics(button: true)` on custom taps, images have `semanticLabel` or are excluded when decorative.
- Safe areas: scrolling content without the bottom bar has `SafeArea(top: false)` or bottom padding from `MediaQuery`.

## Q6: performance basics

- `const` constructors where possible (`fvm flutter analyze` covers most; report `prefer_const_constructors` leftovers).
- Long or unbounded lists use `ListView.builder`/`SliverList.builder`, not `ListView(children: [...map])`: `grep -rnE "children: *\[?\.\.\.|\.map\(.*\)\.toList\(\)|ListView\(\s*children: *[a-z]" lib/features` (a `ListView(children: [...])` of a handful of fixed rows, such as a settings page, is fine; flag a list built from data).
- No work in `build`: no parsing, sorting, `DateFormat(...)` or `NumberFormat(...)` created on every build for large lists, no network or provider reads with side effects.
- Providers for per-screen data are `autoDispose`; a provider that watches too much (a whole list to read one field) uses `select`.
- Images: bounded size (`cacheWidth`/`cacheHeight` or the kit's image widget), no unbounded network image in a list without a placeholder.
- No `Future.delayed` or `Timer` left in a page except behind a fake repository's latency, and timers are cancelled in `dispose`.

## Q7: unbuilt and debug features

Coming-soon states make no request; the "Dev session" panel and the gallery are `kDebugMode`-only; no TODO that ships a dead button. `grep -rniE "TODO|FIXME|XXX|HACK" lib` lists them: Info, not a violation, unless a user can reach a dead control.

## Q8: PR hygiene

Screens that changed have English and Arabic screenshots or a note in the PR; the PR body lists differences from the reference mockup (`docs/design/screens/<n>/code.html`); `AppScreen` placeholders replaced by a real page are deleted; the PR is one concern and under 1,000 changed lines (400 is the soft limit; over it the description must say why).

## Report format

```
## quality-audit: Core.Mobile (targeted | full)
### Q1  format ok|FAIL · analyze ok|FAIL · tests N passed, M failed
### A   arch-audit verdict
### Violations
- Qn | file:line | what is wrong | fix
### Known issues (non-blocking)
### Info
### Clean steps
### Verdict   PASS | FAIL
```

FAIL if Q1 is not clean, arch-audit fails, or any of Q2, Q4, Q5 has a violation. The "Known issues" list is what goes under that heading in the PR body.

## Hard constraints

- Read-only until the user approves a fix; never commit or push.
- Do not change `lib/kit/` here (a kit change is its own PR).
- Never write a test without the test-maintenance approval gate.
- Only `fvm flutter` / `fvm dart`.
