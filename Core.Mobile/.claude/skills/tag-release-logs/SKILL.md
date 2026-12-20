---
name: tag-release-logs
description: Mobile entry for the release chain. The repository has ONE version: the SemVer tag, the GitHub Release notes and the in-app changelog seeding are the repository-wide chain defined in the root tag-release-logs skill; this skill says how to run it when the request comes from mobile work (Core.Mobile/) and what is specific to the Flutter app: the pubspec version and build number, release builds, symbols, and filtering the notes to mobile commits. Use when asked to cut a release tag, bump the version, write release notes, or prepare a demo build while working in Core.Mobile/. Triggers on "what's the next version", "tag a release", "write mobile release notes", "bump the app version". Every phase keeps its own explicit confirmation; nothing is pushed, published or uploaded without it, and nothing is deployed.
---

# tag-release-logs (Core.Mobile entry)

The mobile app, the client and the backend are released together under one `vX.Y.Z` tag. There is no mobile-only tag and no mobile-owned changelog, so follow `.claude/skills/tag-release-logs/SKILL.md` at the repository root for Phases A, B and C, its confirmation gates and its hard constraints. Its scripts are repository-wide and run from the repository root:

```bash
bash .claude/skills/tag-release-logs/scripts/next-version.sh                    # Phase A, read-only
bash .claude/skills/tag-release-logs/scripts/create-tag.sh vX.Y.Z --yes         # only after the user confirmed the version
bash .claude/skills/tag-release-logs/scripts/generate-release-notes.sh <previous-tag-or---root> <tag> <tag>   # Phase B, read-only
```

## What is specific to the mobile app

- **The git tag is the release version.** `version: name+build` in `Core.Mobile/pubspec.yaml` follows it: `name` equals the tag without the `v`, `build` increases on every build given to anyone and never goes down. Changing it is a commit (`chore(mobile): bump version to ...`, through `git-chunk-commits`), made only when the user asks, before the tag.
- **Releases come from `main`.** Only `main`, `stage` and `development` are long-lived. If HEAD is elsewhere, stop and ask. Pushing a tag is a push: ask for the owner's explicit approval first. Never deploy and never upload to a store: a published release deploys nothing here.
- **Notes for mobile.** The scripts categorize the whole repository. For mobile-only notes keep the commits that touch the app (`git log <prev>..<tag> --pretty=%s -- Core.Mobile`), and say in the confirmation that the notes are filtered. Commits scoped `mobile` belong; backend-only commits do not.
- **Build artifacts are not release assets by default.** A release APK is built with `build-ops` (obfuscated, symbols kept outside the repository). Today the release build type is signed with the debug key, so any APK is a **demo build**: say so in the notes and never attach it to a public release. A store-ready bundle needs real release signing first (a build-ops blocker); that is outside this skill.
- **Changelog seeding (Phase C)** reaches only the backend API and needs a token the user supplies in an environment variable; never ask for a password in chat and never write a token to a file. The app does not show a changelog yet, so say so in the Phase C report instead of promising it will appear.
- Do not pick `1.3.5` to `1.3.10`: the backend seeds demo releases with those numbers and the version is unique.
- Commits are Conventional Commits with explicit paths and no AI attribution lines; release notes and tag annotations carry no tool or assistant attribution either.
