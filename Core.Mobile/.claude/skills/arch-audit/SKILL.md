---
name: arch-audit
description: Read-only architecture audit of the Flutter member app in Core.Mobile/ (feature folder anatomy, no cross-feature imports, kit and theme use, hand-written Riverpod, routes only through AppRoutes, no HTTP outside repositories, no hardcoded strings, directional layout, package hygiene). Mirrors the Core.Client arch-audit for Dart. Use when a screen or feature is added or changed in Core.Mobile, before opening a PR to development, or when asked to "audit the mobile architecture", "check the Flutter structure" or "are we following Core.Mobile/CLAUDE.md". Run proactively after any new feature folder, router change or kit change. Does NOT cover the .NET backend (root arch-audit) or the React client (Core.Client arch-audit), security (security-audit), l10n completeness, states and accessibility (quality-audit), or tests (test-maintenance). Only reads and reports.
---

# Core.Mobile arch-audit

Audits the Flutter app in `Core.Mobile/` against `Core.Mobile/CLAUDE.md` and the root `CLAUDE.md`. Run it from `Core.Mobile/`; paths below are relative to it. Use `grep -rn` (or `rg`); Dart tooling goes through `fvm dart` only.

**This skill only reads and reports.** It never edits a file, never runs git write commands, never commits or pushes.

## Targeted vs full audit

- **Targeted** (default before a PR): audit only the files changed against `development`:
  `git diff --name-only origin/development...HEAD -- Core.Mobile/lib Core.Mobile/pubspec.yaml`
  Run every rule below on that list. Rules 4 and 14 always look at the whole diff.
- **Full**: the whole of `lib/` (skip `lib/l10n/generated/`, never committed). Use after a refactor or when asked for a full audit.

State which mode ran at the top of the report.

## Rule 1: feature anatomy

Each folder in `lib/features/<name>/` holds only: `<name>_page.dart` (shell, composes sections, no logic), `<name>_providers.dart`, `<name>_models.dart`, optional `<name>_repository.dart`, and `sections/` (widgets that take values and callbacks only). Sub-pages nest the same shape (`<name>/<sub>/...`).

- **Check:** list `lib/features/*/` and look for loose files with other names, or sections that read a provider.
  `grep -rn "ref\.\(watch\|read\|listen\)" lib/features/*/sections`
- **Violation:** a page that awaits, parses, formats data or reads a repository; a section that reads a provider; a feature file outside this layout.
- **Fix:** move logic to `_providers.dart`, pass values and callbacks into the section.
- **Known exception:** a section may use `ref` for a purely local choice (for example a language sheet writing the locale provider) when the feature has no other place for it; flag it as Info.

## Rule 2: no cross-feature imports

`grep -rn "package:gymhive/features/" lib/features/<name>` where the import names another feature. Shared code moves to `lib/app/` or `lib/kit/`. `lib/app/` may import features (router, shell); features never import `lib/app/router.dart` internals except `AppRoutes`.

## Rule 3: Material import

`grep -rn "package:flutter/material.dart" lib test` must return nothing. The import is `package:material_ui/material_ui.dart`. Imports are always `package:gymhive/...` (`always_use_package_imports`), single quotes (`prefer_single_quotes`); `fvm flutter analyze` enforces both, so report only what analyze would miss.

## Rule 4: the kit is not changed inside a feature PR

`git diff --name-only origin/development...HEAD -- Core.Mobile/lib/kit` must be empty in a feature PR. A kit change is its own small PR. If the diff touches `lib/kit/`, report it and ask for a split. A new widget enters the kit only when a second feature needs it (`lib/kit/README.md`).

## Rule 5: kit widgets instead of raw ones

`grep -rnE "\b(ElevatedButton|FilledButton|TextButton|OutlinedButton|IconButton|TextField|TextFormField|Card|ListTile|CircleAvatar|CircularProgressIndicator|LinearProgressIndicator|BottomNavigationBar|NavigationBar|Chip|FilterChip|TabBar|AlertDialog|SnackBar)\(|showDialog\(|showModalBottomSheet\(|ScaffoldMessenger" lib/features lib/app`

Each hit with a kit equivalent (`lib/kit/README.md` table: `AppButton`, `AppIconButton`, `AppTextField`, `AppCard`, `AppListTile`, `AppAvatar`, `AppFilterChip`, `AppTabs`, `showAppSheet`, `showAppConfirmDialog`, `showAppSnackBar`, `AppStateView`, skeletons) is a violation. `AppBottomNav` is used once, by the app shell. `lib/gallery/` and `lib/kit/` are exempt.

## Rule 6: no style literals

Colors, spacing and radii come from `AppColors`, `AppSpacing`, `AppRadii` (`lib/kit/theme/`); text from `Theme.of(context).textTheme`.
`grep -rnE "Color\(0x|(^|[^A-Za-z])Colors\.|BorderRadius\.circular\([0-9]|EdgeInsets[A-Za-z.]*\([^)]*[0-9]|SizedBox\((width|height): [0-9]|fontFamily|TextStyle\(" lib/features lib/app | grep -vE ":[0-9]+:\s*//"` (the `(^|[^A-Za-z])` stops `AppColors.` matching `Colors.`; the last `grep -v` drops comment lines)

- `fontFamily` anywhere outside `lib/kit/theme/` is always a violation (the theme picks Barlow Condensed, Inter, IBM Plex Sans Arabic).
- Brand text uses `AppColors.accent`, not `AppColors.primary` (a fill). Dark theme only: no `Brightness.light`, no light `ThemeData`.
- Numbers shown in points, ranks and times use `.tabular`.

## Rule 7: direction-safe layout

`grep -rnE "EdgeInsets\.(only|fromLTRB)|Alignment\.(centerLeft|centerRight|topLeft|topRight|bottomLeft|bottomRight)|Alignment\(|TextAlign\.(left|right)|Positioned\(|\bleft:|\bright:|Radius\.circular.*left|BorderRadius\.only\(.*(topLeft|topRight|bottomLeft|bottomRight)" lib/features lib/app | grep -vE ":[0-9]+:\s*//"` (drop comment lines)

Use `EdgeInsetsDirectional`, `AlignmentDirectional`, `PositionedDirectional`, `BorderRadiusDirectional`, `TextAlign.start|end`. A `left:`/`right:` that is not a layout argument (for example a map key) is a false positive.

## Rule 8: no hardcoded user-facing strings

`grep -rnE "(Text|SelectableText)\(\s*'|(title|label|hint|hintText|tooltip|semanticLabel|subtitle|message|errorText|helperText|description): '" lib/features lib/app | grep -vE ":[0-9]+:\s*//"`

Every string goes through `AppLocalizations` and exists in both `lib/l10n/app_en.arb` and `app_ar.arb`. Exempt: `lib/gallery/`, tests, non-UI strings (route names, keys, log tags), format-only text such as a citation marker `'[${rank}]'`, and the sample data a fake repository returns (`*_repository.dart`): report that last one as Info, since it is replaced by API data. A `Text(value)` where `value` is API data is fine.

## Rule 9: numbers and dates use the app language

Western digits in both languages: format with `intl` and `Localizations.localeOf(context)` (plain `ar`).
`grep -rnE "ar_[A-Z]{2}|Locale\('ar',|NumberFormat\([^)]*'ar|DateFormat\([^)]*'ar|toStringAsFixed" lib/features lib/app`
A regional Arabic locale switches to Arabic-Indic digits: always a violation. `toStringAsFixed` for a user-visible value is a violation (use `NumberFormat`).

## Rule 10: no HTTP outside repositories

`grep -rnE "package:(http|dio|chopper|retrofit)|dart:io|HttpClient|Uri\.parse\(" lib`

Widgets, sections and providers never call HTTP. Network code lives only in `lib/infrastructure/api/` (S0.3): the generated client in `generated/`, Dio in `core/`, and the `<domain>_api.dart` files features use through their providers; `test/architecture_test.dart` enforces the imports. A repository still on fake data returns data shaped like the stub DTOs: no invented endpoints, no sample data presented as real. `dart:io` for file paths in a repository is fine; report it as Info.

## Rule 11: Riverpod by hand

`grep -rnE "riverpod_annotation|riverpod_generator|build_runner|@riverpod|@Riverpod|part '.*\.g\.dart'|freezed|json_serializable" lib pubspec.yaml`
must return nothing outside the generated API client: providers are written by hand. The only exceptions are `build_runner` and `json_serializable` in `pubspec.yaml`, `build.yaml` (limited to `lib/infrastructure/api/generated/`) and the `part '*.g.dart'` lines inside that folder. Also flag `ChangeNotifier`, `setState` holding data shared across widgets, global mutable singletons, and a provider that is created inside `build`. `Provider.autoDispose` for per-screen data is preferred.

## Rule 12: routes only through AppRoutes

- `grep -rnE "(context|router)\.(go|push|pushReplacement|replace)\(\s*'" lib` must be empty: use `AppRoutes` constants (`lib/app/router.dart`).
- `grep -rn "GoRoute(" lib` outside `lib/app/router.dart` is a violation.
- Tab pages open with `context.go`, full-screen pages with `context.push`. Parameter names are API ids (`bookingId`, `postId`).
- Every `AppScreen` value (`lib/app/app_screen.dart`, if present) must still be used by a `PlaceholderPage`; a value whose real page exists is dead and must be deleted. Check with `grep -rn "AppScreen\.<value>" lib`.
- Deep links are `gymhive://app/...` (`AppDeepLinks`) and each redirects to a page inside its tab.

## Rule 13: gyms are never hardcoded

`grep -rniE "gymhive|gym hive" lib/features lib/app --include=*.dart | grep -v "package:gymhive"`: ignore identifiers such as the `GymhiveApp` class and comments; report a string literal gym name, logo asset or brand color. Gym data belongs to the active gym: a provider that holds gym data must watch the active gym id so a switch drops it.

## Rule 14: package hygiene

- `git diff origin/development...HEAD -- Core.Mobile/pubspec.yaml`: a new dependency needs the team's agreement (report it, never approve it).
- Every dependency in `pubspec.yaml` is imported somewhere. List them with `fvm dart pub deps --style=list --no-dev | grep -E "^- [a-z_]+ " ` (direct dependencies), then `grep -rln "package:<name>/" lib test` for each. Skip `flutter`, `flutter_localizations` and `flutter_lints`/dev tooling used only by the analyzer. An unused package is a violation.
- No dependency on a git or path source; no `dependency_overrides`.
- `lib/gallery/` is debug-only: it is reachable only under `kDebugMode`.

## Rule 15: unbuilt features show coming-soon and call nothing

A route without a real page uses `PlaceholderPage`; a screen whose backend is missing shows `AppStateView.comingSoon` and makes no request. Never a button that does nothing and never a fake success.

## Report format

```
## arch-audit: Core.Mobile (targeted | full)
### Summary   files checked, rules run, counts
### Violations
- Rule N | lib/features/x/y.dart:LINE | what is wrong | fix
### Info      exceptions and judgement calls
### Clean rules   list
### Verdict   PASS | FAIL
```

FAIL on any violation. Never fix inside this skill: hand the list to the user, then fix on request.

## Hard constraints

- Read-only: no edits, no commits, no pushes.
- Never modify `lib/kit/` from here; report findings in it, do not patch them.
- Only `fvm flutter` / `fvm dart`, never bare `flutter` or `dart`.
- Do not run the full test suite; that belongs to quality-audit and test-maintenance.
