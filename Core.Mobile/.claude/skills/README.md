# Claude Code skills for the Flutter app

Skills for `Core.Mobile/`. They mirror the dashboard skills in `Core.Client/.claude/skills/` and the repository skills in `.claude/skills/` (see that README for the shared conventions). Run every skill from `Core.Mobile/`; paths inside are relative to it, or to the repository root where they say so.

Facts every mobile skill follows: Flutter through `fvm` only (`fvm flutter`, `fvm dart`, version in `.fvmrc`); rules in `Core.Mobile/CLAUDE.md` and the root `CLAUDE.md`; Conventional Commits with explicit paths (never `git add -A` / `git add .`), no AI attribution lines, ask before every push; no keys, tokens or passwords in any file; the full test suite runs once before a PR (CI skips tests on PRs into `development`).

## Index

Type: R = read-only (reports), E = edits files (after approval), G = changes git state.

| Skill | Type | What it does |
|---|---|---|
| `arch-audit` | R | 15-rule scan of the app: feature anatomy, no cross-feature imports, kit and theme use, hand-written Riverpod, routes only through `AppRoutes`, no HTTP outside repositories, no hardcoded strings, directional layout, packages |
| `security-audit` | R | Mobile security review (token storage, secrets, deep links, manifest and permissions, network, signing, obfuscation, logs, WebView, supply chain); reuses the root skill's method and reference files |
| `quality-audit` | R then E (gated) | Combined gate: format, analyze, tests, `arch-audit`, l10n en and ar, RTL, loading/empty/error states, accessibility, performance basics, then `test-maintenance` |
| `test-maintenance` | E (`test/`, only after approval) | Audits and extends the widget and unit tests; proposal table first |
| `api-client-sync` | R then E (gated) | Compares the generated Dart client and repositories with the backend's `/openapi/v1.json`; regenerates and fixes after approval |
| `build-ops` | R (build outputs only) | Toolchain health check, debug and release builds, versioning, demo APK, release readiness |
| `docs-sync` | E (`Core.Mobile/README.md`, `CLAUDE.md`) | Updates the mobile docs after approval |
| `git-chunk-commits` | G (commits only, never pushes) | Groups mobile changes into Conventional Commits after approval |
| `smart-rebase-to-stage` | G (rewrites history; push only on confirmation) | Mobile entry to the root rebase skill: stacked branches, ARB/router/`pubspec.lock` conflict rules, Flutter verification |
| `tag-release-logs` | G (each step confirmed) | Mobile entry to the root release chain: pubspec version, demo-build caveat, filtered notes |

Not mirrored: `db-ops` (no database in the app), `api-collection-sync` and `docs-api-sync` (backend collections; `api-client-sync` is the mobile counterpart, and `docs-sync` is a single skill).

## Before opening a PR to development

`Core.Mobile/CLAUDE.md` lists the checks. In order: format, analyze and tests; `arch-audit` on the changed files; `quality-audit`; `security-audit` when the PR touches auth, storage, deep links, permissions, network or the AndroidManifest; `api-client-sync` when the backend contract changed. Blockers are fixed first, non-blocking findings go under "Known issues" in the PR body.

## Recommended run order for a full quality pass

1. `build-ops` (health check: the toolchain and the three CI commands pass)
2. `arch-audit`
3. `quality-audit` (includes a hand-off to `test-maintenance`)
4. `security-audit` (when the PR touches the areas above, and before a release)
5. `api-client-sync` (when the backend contract changed)
6. `docs-sync`
7. `git-chunk-commits`, then `smart-rebase-to-stage` if the base moved, then `tag-release-logs` for a release

## What the skills never do

Never edit `lib/kit/` from an audit, never change app code in an audit, never print or store a secret, never commit or push without the user's approval, never deploy or upload a build, never run bare `flutter` or `dart`.
