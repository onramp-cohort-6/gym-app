# CLAUDE.md

Rules for the GYMHIVE member app (Flutter, Android first). The root `CLAUDE.md` also applies: branches, commits,
pull requests, no AI attribution lines, ask before every push.

## Commands

Run them in `Core.Mobile/`, always through `fvm` so everyone uses the version in `.fvmrc`.

| Command | Purpose |
|---|---|
| `fvm flutter pub get` | Install packages and generate the localizations |
| `fvm flutter run` | Run on the open emulator or device |
| `fvm dart format .` | Format (CI fails on unformatted files) |
| `fvm flutter analyze` | Static analysis (CI) |
| `fvm flutter test` | Tests. CI skips them on pull requests into `development`, so run them yourself |
| `fvm flutter build apk --debug` | Android build |
| `tool/generate_api.sh` | Regenerate the API client (`--from <url>` takes a new snapshot first) |

## Structure

```
lib/
  main.dart
  app/                 app widget, router, tab shell, locale
  kit/                 shared theme and widgets (kit.dart exports them)
  gallery/             every kit widget on one page, debug builds only
  infrastructure/api/  <domain>_api.dart files with their providers; core/ (hand-written), generated/ (never edit)
  l10n/                app_en.arb, app_ar.arb (generated/ is not committed)
  features/<name>/     one folder per feature
```

A feature mirrors the React client's anatomy. Add a file only when it is needed:

```
features/<name>/
  <name>_page.dart       page shell: composes sections, no logic
  <name>_providers.dart  Riverpod providers: state, actions, data loading
  <name>_models.dart     typed models
  sections/              widgets that take values and callbacks only
```

- A feature does not import another feature. Shared code moves to `app/` or `kit/`.
- Import Material from `package:material_ui/material_ui.dart`, not `package:flutter/material.dart`: Flutter moved it
  to its own package.

## Adding a screen

1. Find its reference in `docs/design/SCREEN_MAP.md` and open only that HTML file.
2. Read its row in `docs/design/IMPLEMENTATION_NOTES.md`. Mockups decide the look, never the behaviour. The API and
   `docs/gym/er-diagrams.md` win.
3. Add the path to `AppRoutes` and the route to `lib/app/router.dart`. Pages inside a tab go in that tab's branch;
   full-screen pages go next to the shell route.
   Open a tab page with `context.go` and a full-screen page with `context.push`, so back returns to where the member
   was. Parameter names are the API ids (`bookingId`, `postId`). A screen without a page uses `PlaceholderPage` with
   a name from `AppScreen`; delete the `AppScreen` value when the real page replaces it.
   Deep links are `gymhive://app/...` (`AppDeepLinks`); each redirects to the page inside its tab.
4. Add every text to both ARB files.
5. Check it on the emulator in English and Arabic. Attach screenshots and list differences from the reference in the PR.

## Rules

- **Style**: colors, spacing and radii come from `AppColors`, `AppSpacing` and `AppRadii` (`lib/kit/theme/`), text
  styles from `Theme.of(context).textTheme`. No literals in features. Dark theme only.
- **Fonts**: never set a `fontFamily`. The theme picks Barlow Condensed and Inter for English and IBM Plex Sans Arabic
  for Arabic. Use `.tabular` on a text style for points, ranks and times.
- **Brand color**: `AppColors.primary` is a fill. For brand-colored text use `AppColors.accent`, but not for small text
  on `surfaceElevated`.
- **Widgets**: import `package:gymhive/kit/kit.dart` and use a kit widget when there is one (`lib/kit/README.md`). Feature-specific widgets stay in the feature. A kit change is its
  own small pull request.
- **Text**: no hardcoded user-facing strings, including tooltips and semantic labels.
- **Numbers**: Western digits (0-9) in both languages. Format numbers and dates with `intl` and the app's language
  (`Localizations.localeOf(context)`), which is plain `ar` for Arabic. Never pass a regional Arabic locale such as
  `ar_EG`: it switches to Arabic-Indic digits.
- **Direction**: use `EdgeInsetsDirectional`, `AlignmentDirectional` and `start`/`end`, never left/right.
- **Safe areas**: the app draws behind the Android system bars. A page with a `Scaffold` and `AppBar` is covered;
  scrolling content without the bottom bar needs `SafeArea(top: false)` or bottom padding from `MediaQuery`.
- **Accessibility**: touch targets of at least 48dp, labels on icon-only buttons, no meaning by color alone, no
  clipped text at large font sizes.
- **State**: Riverpod providers, written by hand (no code generation). Local `setState` is fine for purely visual state.
  The generated API client (`lib/infrastructure/api/generated/`, `build.yaml`) is the only generated code.
- **Data**: widgets never call HTTP. No invented endpoints and no sample data presented as real.
- **API**: features use only the `lib/infrastructure/api/<domain>_api.dart` providers, never Dio, `core/` or
  `generated/` (`test/architecture_test.dart` checks it). Never edit `generated/` or `openapi/v1.json` by hand: run
  `tool/generate_api.sh`. An API file re-exports only the generated types it uses.
- **API errors**: show `apiErrorMessage(l10n, error)` (`lib/app/api_error_messages.dart`), never the API's `message`.
- **Unbuilt features**: show a coming-soon state and make no request.
- **Gyms**: never hardcode a gym's name, logo or colors. Gym data belongs to the active gym and is dropped on a switch.
- **Packages**: agree on a new dependency with the team first.

## Before opening a PR to development

CI runs only format and analysis on a PR into `development`, so run the rest yourself. Always, in this order, and paste
a short result of each in the PR body:

1. `fvm dart format .`, `fvm flutter analyze`, `fvm flutter test`: all must be clean.
2. The `arch-audit` skill on the changed files.
3. The `quality-audit` skill (l10n en and ar complete, RTL, loading, empty and error states).
4. The `security-audit` skill when the PR touches auth, storage, deep links, permissions, network or the
   AndroidManifest.
5. The `api-client-sync` skill when the backend contract changed.

Fix a blocker before opening the PR. List non-blocking findings under "Known issues" in the PR body. The skills are in
`Core.Mobile/.claude/skills/` (index in its `README.md`).
