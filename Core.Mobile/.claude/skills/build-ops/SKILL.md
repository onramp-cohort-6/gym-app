---
name: build-ops
description: Build and release hygiene for the Flutter member app in Core.Mobile/: fvm and Flutter version, pub get and l10n generation, format, analyze, tests, debug and release builds (apk, appbundle), versioning, demo APK sharing, and a release-readiness check (signing, permissions, obfuscation, nothing secret in git). Use when asked to "build the app", "make a demo APK", "check the toolchain", "is the release ready", "why does the build fail" or before a tag. Read-only except for the build outputs under build/ and the symbols directory outside the repository. Does NOT deploy, upload to a store, sign with real keys, commit or push. Mirrors the Core.Client build-ops for Flutter.
---

# Core.Mobile build-ops

Run from `Core.Mobile/`. **Only `fvm flutter` / `fvm dart`**, never bare `flutter` or `dart`, so everyone uses `.fvmrc`. On this Linux machine load the Android environment first: `source <(sed -n '/# flutter-android-setup/,$p' ~/.bashrc); export PATH="$PATH:$HOME/.pub-cache/bin"`.

## Health check (run in this order, stop at the first FAIL)

| # | Command | PASS means |
|---|---|---|
| 1 | `fvm install` then `fvm flutter --version` | the version equals `.fvmrc` |
| 2 | `fvm flutter pub get` | no resolution errors; generates `lib/l10n/generated/` (not committed) |
| 3 | `fvm flutter doctor` | Android toolchain and a device or emulator OK (licenses: `fvm flutter doctor --android-licenses`, once) |
| 4 | `fvm dart format --output=none --set-exit-if-changed .` | no file would change (CI fails on this) |
| 5 | `fvm flutter analyze` | "No issues found" (CI fails on this) |
| 6 | `fvm flutter test` | all pass; CI skips tests on PRs into `development`, so run them yourself |
| 7 | `fvm flutter build apk --debug` | an APK at `build/app/outputs/flutter-apk/app-debug.apk` |

Print one PASS/FAIL line per step with the first error. A FAIL in 4 to 6 is fixed by the PR author, not here.

## Environment and config audit (read-only)

- `.fvmrc` pins Flutter; `pubspec.yaml` `environment.sdk` is compatible. CI (`.github/workflows/mobile.yml`) follows the stable channel, not `.fvmrc`: report drift between them as Info.
- `version:` in `pubspec.yaml` is `name+build` (for example `0.1.0+1`). The build number must grow with every build given to anyone; the name follows the release tag (see `tag-release-logs`).
- `android/`: `minSdk`, `targetSdk`, `applicationId`, the `INTERNET` permission in the **main** manifest (a new Flutter project only has it in `debug/` and `profile/`; a release build without it cannot reach the API; the main manifest has it since the "release build basics" fix), `allowBackup`, `usesCleartextTraffic`.
- `android/app/build.gradle.kts`: report whether the release build type still uses the debug signing config (it does today, with a TODO). That is acceptable for a demo APK and a **blocker** for a store build.
  - **TODO (delivery ticket #216, "Signed release APK shared by link"):** release signing, `isMinifyEnabled`/`isShrinkResources` and the obfuscation flags are deliberately left for that ticket. Do not add them from this skill or in an unrelated PR; when #216 lands, turn this item into a PASS/FAIL check and remove the TODO.
- `.gitignore` covers `build/`, `.dart_tool/`, `android/local.properties`, `android/key.properties`, `*.jks`, `*.keystore`, and the symbols folder. `git ls-files | grep -iE "\.jks$|\.keystore$|key\.properties|local\.properties"` is empty.
- `.dockerignore` and other root files: do not touch (rules in the root `CLAUDE.md`).

## Release builds

Only when asked. The signing values come from the environment or CI secrets, never from a file in the repository, and never from this skill.

```bash
fvm flutter build apk --release --obfuscate --split-debug-info=../.symbols/mobile
fvm flutter build appbundle --release --obfuscate --split-debug-info=../.symbols/mobile
```

- Keep the symbols directory **outside** the repository (or ignored) and archive it per build number: it is needed to read a crash stack.
- Outputs: `build/app/outputs/flutter-apk/app-release.apk`, `build/app/outputs/bundle/release/app-release.aab`. They stay in `build/` (ignored); never commit them.
- With the debug signing config an APK is installable for a demo only: say so in the hand-off.
- Check the result: `ls -l` the file, and report size. Do not upload anywhere.

## Demo APK sharing

1. Build a release APK (above) with the next build number: bump `+N` in `pubspec.yaml` only when the user asks (that is a commit, handled by `git-chunk-commits`).
2. Report the absolute path and size. Share with the user through the app's file-send mechanism or let them copy it; never publish it to a public place, a package registry or a store, and never attach it to a public issue.
3. Tell testers: Android only, a debug-signed build, install from unknown sources, no real accounts or data (the app runs on fake repositories until the API client lands).

## Regression guard

After a build problem is fixed, name the check that would have caught it (a missing `pub get`, a stale generated l10n, an unformatted file, a missing manifest permission) so the PR template or CI can gain it. Do not edit CI from here.

## Hard constraints

- Never deploy, upload to a store, or sign with a real key; never create or print a keystore, password or token.
- Never edit `.env`-like files, `local.properties` or `key.properties`.
- Never commit or push; never kill a process you did not start (an emulator the user started stays running).
- Never change app code to make a build pass without telling the user.
- Only `fvm flutter` / `fvm dart`.
