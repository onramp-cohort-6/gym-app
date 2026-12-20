---
name: security-audit
description: Security audit of the Flutter member app in Core.Mobile/ (Android first): token storage, secrets in code and assets, deep-link and intent validation, Android manifest and permissions, cleartext traffic, release signing kept out of git, obfuscation and shrinking, personal data in logs, WebView use, dependency and CI supply chain. A mobile-scoped entry that reuses the root security-audit methodology and reference files instead of copying them. Use when a PR touches auth, storage, deep links, permissions, network or the AndroidManifest, before a release build, or when asked to "audit the mobile app security", "check the Android manifest" or "security review Core.Mobile". Does NOT cover the .NET backend or the React client (their own security-audit copies). Read-only: it never edits the repository, never commits or pushes.
---

# Core.Mobile security-audit

Scope: `Core.Mobile/` only: `lib/`, `android/` (manifest, Gradle, signing, resources), `pubspec.yaml` and `pubspec.lock`, `assets/`, and `.github/workflows/mobile.yml`. The API is an untrusted boundary seen from here. Run from `Core.Mobile/`. Only `fvm flutter` / `fvm dart`.

## How this skill relates to the root one

The method (trust boundaries, evidence, validation, reporting, severity) lives in the root skill. Read it and follow it; do not copy it here:

- `.claude/skills/security-audit/SKILL.md` (operating modes, phases, report schema: use **guidance mode** for a focused PR review, **full audit mode** only when the user asks for one)
- `.claude/skills/security-audit/DESKTOP-MOBILE-AND-LOCAL-IPC.md` (mobile and local-IPC attack classes; read it first)
- `.claude/skills/security-audit/CLIENT-SIDE.md` (client-side storage, URL handling, rendering)
- `.claude/skills/security-audit/SUPPLY-CHAIN-AND-RELEASE.md` (dependencies, CI, signing, release)

Set `scope_paths` to `Core.Mobile/`. Output files of a full audit go to an output directory outside the repository, never into it. A candidate without a concrete attacker, asset and outcome is not a finding.

## Mobile checklist

Run each item as evidence-first: grep, read the file, state what an attacker gains. Item names are stable so reports can cite them.

**M1 Token storage.** The refresh token and any session secret are kept only in platform secure storage (Android Keystore through a secure-storage package), never in `SharedPreferences`, a file, a database, a provider's initial value or a log. The access token lives in memory.
`grep -rnE "SharedPreferences|shared_preferences|\bFile\(|writeAsString|sqflite|\bhive\b|hive_flutter|\bisar\b" lib | grep -v "package:gymhive"` then read each hit (the `grep -v` drops the app's own package name). Until real auth lands, report "no token persistence yet" as Info and note that a secure-storage package needs the team's agreement.

**M2 Secrets in code and assets.** No API keys, tokens, passwords, signing material or Firebase server keys in `lib/`, `assets/`, `android/`, `pubspec.yaml` or CI.
`grep -rniE "(api[_-]?key|secret|password|passwd|token)[A-Za-z_]*[\"']?\s*[:=]\s*[\"'][^\"'/][^\"']{7,}|bearer [A-Za-z0-9._-]{16,}|BEGIN (RSA|PRIVATE)|AKIA[0-9A-Z]{12}|AIza[0-9A-Za-z_-]{20}|ghp_[0-9A-Za-z]{20}|sk_(live|test)_" --exclude-dir=l10n lib assets android ../.github/workflows/mobile.yml`
The l10n folder is excluded (labels such as "Password" are copy, not secrets), a value starting with `/` is a route path such as `forgotPassword = '/forgot-password'`, and design tokens (`AppColors`, `app_tokens.dart`) are not secrets: the pattern only matches a name assigned a long string literal. Never print a matched value: report file and line only. `--dart-define` values for a base URL are fine; for a key they are not secret on a device either.

**M3 Deep links and intents.** `gymhive://app/...` (`AppDeepLinks`) and any intent filter are untrusted input. Every deep link is parsed by `AppDeepLinks`/the router, ids are validated before use, unknown paths fall back to a safe page, and no link performs an action (join, leave, delete, pay) without a confirmation screen. `grep -rn "AppDeepLinks\|Uri\.\|launchUrl\|canLaunchUrl" lib`. In the manifest every `<intent-filter>` has a reason; a custom scheme can be claimed by another app, so a link must never carry a token or a secret.

**M4 Manifest and permissions** (`android/app/src/main/AndroidManifest.xml`, plus `debug/` and `profile/` variants):
- `android:exported` is explicit on every component with an intent filter; only `MainActivity` is exported.
- `android:allowBackup="false"` (or a `dataExtractionRules`/`fullBackupContent` that excludes secure data); `android:debuggable` is never set in a release manifest.
- The permission list is the minimum: report each `<uses-permission>` and ask which screen needs it. `INTERNET` is required for a release build and is normally only in the `debug/` and `profile/` manifests of a new Flutter project, so check that `main` has it before shipping. No `READ_EXTERNAL_STORAGE`, `SYSTEM_ALERT_WINDOW`, `READ_SMS`, `ACCESS_BACKGROUND_LOCATION` without a written reason.
- No `android:sharedUserId`, no `tools:ignore` hiding a lint security warning.

**M5 Network.** HTTPS only: `grep -rn "http://" lib android assets` (a `localhost`/`10.0.2.2` dev URL behind `kDebugMode` is allowed). `android:usesCleartextTraffic` is absent or false in release; a `network_security_config.xml`, if present, does not trust user CAs in release and has no blanket `cleartextTrafficPermitted="true"`. No `badCertificateCallback` that returns true, no disabled certificate checks. Certificate pinning is a decision to record, not a finding by itself.

**M6 Release signing.** `android/app/build.gradle.kts` must not sign a release build with the debug key once a release is shipped (today it does, with a TODO: report as a known Medium until the team sets up release signing). No keystore, `key.properties`, `*.jks`, `*.keystore` or passwords in git: `git ls-files | grep -iE "\.jks$|\.keystore$|key\.properties|local\.properties"` must be empty, and `.gitignore` must list them. Signing values come from environment or CI secrets.

**M7 Obfuscation and shrinking.** Release builds use `--obfuscate --split-debug-info=<dir>` and R8 (`isMinifyEnabled = true`, `isShrinkResources = true`, a ProGuard file if a plugin needs it). The symbols directory is kept out of the repository and out of the APK. Obfuscation is hardening, not protection: do not rate a missing flag above Low unless a secret is also embedded.

**M8 Personal data in logs.** `grep -rnE "print\(|debugPrint\(|log\(|developer\.log|Logger" lib`: no tokens, emails, phone numbers, names, join codes, health or booking details, or full API bodies. Crash reporters (if added) must scrub the same. Tests and `lib/gallery/` are exempt.

**M9 WebView and external content.** `grep -rnE "webview|WebView|InAppBrowser|launchUrl|url_launcher" lib pubspec.yaml`. A WebView needs an origin allowlist, JavaScript off unless needed, no `addJavaScriptChannel` bridge exposing tokens, no file access. API-provided URLs shown as links pass a scheme check (`https` only). Images from the API are loaded over HTTPS only.

**M10 Input trust.** Everything from the API, a deep link, a push payload or a share intent is untrusted: ids and enums validated, text rendered as text (never as markup), lengths bounded. Member-visible data of one gym is dropped on a gym switch (no cross-gym leakage in providers or caches).

**M11 Debug-only code.** The "Dev session" panel and the kit gallery are reachable only when `kDebugMode` is true and cannot be triggered by a deep link in release. `grep -rn "kDebugMode" lib`; a debug login, a fixed token or a bypass flag in a release path is a High.

**M12 Supply chain.** `pubspec.lock` is committed and was updated only with the dependency change that needed it. No git/path dependencies, no `dependency_overrides`. Every package is justified in the PR that adds it. In `.github/workflows/mobile.yml`, third-party actions are pinned to a commit SHA, `permissions` are minimal, and no secret is echoed. Note that CI follows the stable Flutter channel instead of `.fvmrc` (reproducibility, not a vulnerability).

## Report format

Follow the root skill's schema for a full audit. For a focused PR review use:

```
## security-audit: Core.Mobile (PR review | full)
### Summary   items checked (M1-M12), counts by severity
### Findings
- M# | severity | file:line | attacker, asset, outcome | smallest fix
### Info      not-applicable items and why (for example "no auth code yet")
### Clean items
### Verdict   PASS | FAIL (FAIL on any High or Critical, or any Medium the PR introduces)
```

## Hard constraints

- Read-only against the repository: output only in the reply or in an output directory outside it; never commit or push.
- Never print, copy or store a secret value; cite location only. Never contact a real service.
- Do not test against a production backend or a real device account; use the emulator and local fakes.
- Do not patch vendored or generated code (`lib/kit/` findings are reported, not fixed; `lib/l10n/generated/` is not committed).
- Only `fvm flutter` / `fvm dart`.
