---
name: tag-release-logs
description: >
  Client-side entry for the release chain. This repository is one repo with ONE version, so cutting a
  release (Phase A SemVer tag from Conventional Commits, Phase B GitHub Release with categorized notes,
  Phase C seeding the in-app changelog through the API) is the repository-wide chain defined in the
  tag-release-logs skill in the repository root .claude/skills; this skill tells you how to run it
  when the request comes from client work (Core.Client/) and what is specific to the client. Use when
  asked to cut a release tag, bump the version, publish a GitHub Release, write release notes or seed
  the changelog while working in Core.Client/. Triggers on "what's the next version", "tag a release",
  "ship vX.Y.Z", "publish a release", "write release notes", "seed the changelog for vX.Y.Z". Every
  phase keeps its own explicit confirmation; nothing is pushed or published without it, and nothing
  is deployed.
---

# tag-release-logs (Core.Client entry)

The client and the backend are released together under one `vX.Y.Z` tag. There is no client-only tag, no
client-only GitHub Release and no client-owned changelog table, so there is nothing to duplicate here:
follow `.claude/skills/tag-release-logs/SKILL.md` at the repository root for Phases A, B and C, its
confirmation gates and its hard constraints. Its scripts are repository-wide and are run from the
repository root:

```bash
bash .claude/skills/tag-release-logs/scripts/next-version.sh                    # Phase A, read-only
bash .claude/skills/tag-release-logs/scripts/create-tag.sh vX.Y.Z --yes         # only after the user confirmed the version
bash .claude/skills/tag-release-logs/scripts/generate-release-notes.sh <previous-tag-or---root> <tag> <tag>   # Phase B, read-only
```

(`Core.Client/.claude/skills/tag-release-logs/scripts/` holds identical copies from the standalone
starter; use the root ones so the two never drift.)

## What is specific to the client

- **Version source of truth** is the git tag. `Core.Client/package.json`'s `version` is not the release version and this skill never bumps it.
- **Releases come from `main`.** Only `main`, `stage` and `development` are long-lived; if HEAD is on another branch, stop and ask whether the user really wants to tag a non-`main` commit. Pushing a tag is a push: ask for the owner's explicit approval first. Never deploy; a published release deploys nothing in this repository (`deploy-staging.yml` is manual and disabled, and none triggers on `release: published`).
- **Client-visible changes for the notes.** The scripts categorize the whole repository's Conventional Commits. When the user wants client-only notes or changelog entries, keep the commits that touch `Core.Client/` (for example `git log <prev>..<tag> --pretty=%s -- Core.Client`), and say in the confirmation that the notes are filtered. Commits scoped `client`, a client feature area, `deps`, `kit`, `core` or `locales` usually belong; backend-only commits do not.
- **Phase C reaches the backend API only.** Entries are posted to `/api/v1/changelog` (needs a token for a caller with `changelog.write`, supplied by the user in `$CHANGELOG_API_TOKEN`; never ask for a password in chat). Local base URL default is `http://localhost:5121` (the API's http profile; the Vite dev server on 5273 proxies `/api` to `https://localhost:7125`). The API takes `ChangelogEntryType` as a number (Added 0, Changed 1, Deprecated 2, Removed 3, Fixed 4, Security 5) and dates as `ddMMyyyy HH:mm:ss` UTC.
- **The client Changelog page is still demo data** (`src/features/changelog/index.tsx`, flagged in `src/configs/features.config.ts`), so a seeded release does not appear there until that page is wired to `GET /api/v1/changelog`. Say so in the Phase C report instead of promising it will show.
- Do not pick `1.3.5` to `1.3.10` as a version: the backend seeds demo releases with those numbers and `ChangelogRelease.Version` is unique.
- Commits are Conventional Commits with explicit paths and no AI attribution lines; release notes and tag annotations carry no tool or assistant attribution either.
