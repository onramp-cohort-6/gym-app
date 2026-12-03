---
name: docs-sync
description: Updates Core.Client/README.md and Core.Client/CLAUDE.md (the React client docs only; the backend docs in docs/backend/ and the root README/CLAUDE.md belong to the repository-root docs-sync skill) to reflect the current state of the client code. Edits documentation only, after the user approves the section list. Run after any change — new feature, new endpoint, new domain interface, new config key, new store, new package, or completed migration off the mock layer. Triggers on phrases like "update the docs", "update readme", "sync the docs", "update claude.md", "docs are out of date", "reflect the changes in the readme", "update documentation", or "keep docs in sync".
---

# Docs Sync

Keeps `Core.Client/README.md` and `Core.Client/CLAUDE.md` accurate after client code changes. Paths below are relative to `Core.Client/`. The repository-root `CLAUDE.md` wins where it differs (ports: API https 7125, Vite 5273; layout; rules); if the client docs still carry older numbers (5173, 7025, "backend/" and "frontend/" folders, `git subtree`), correct them only as part of an approved update, never silently. Never edit `src/kit/` or `src/core/`, and never add or reword a rule in a CLAUDE.md on your own. Reads the actual codebase — never guesses or hallucinates content.

---

## Step 1 — Understand what changed

Run `git diff HEAD` to see all uncommitted changes. If changes are staged, also run `git diff --cached`. If the user describes the change verbally (e.g. "I added a workspaces export page"), use that as the signal too.

From the diff, build a change inventory:

| Changed area | Files that signal it |
|---|---|
| New feature/page | New folder under `src/features/<Name>/` |
| New API endpoint | New entry in `src/configs/endpoint.config.ts` + new `api*` function in `src/infrastructure/api/*.ts` |
| New domain interface/entity | Changes in `src/domain/interfaces/` or `src/domain/base/` |
| New route | Changes in `src/configs/routes.config/` (`routes.config.ts`, `authRoute.ts`, `othersRoute.ts`) |
| New nav entry | Changes in `src/configs/navigation.config.ts` or `src/configs/navigation-icon.config.tsx` (the `src/kit/configs/` files are re-export shims) |
| New feature key / coming-soon flag | `src/configs/featureKeys.ts`, `src/configs/features.config.ts` (and the README coming-soon table) |
| New shared component folder | New folder under `src/components/` |
| New Zustand store | New file in `src/store/` |
| New npm package | Changes in `package.json` dependencies/devDependencies |
| New config key | Changes in `src/configs/*.config.ts` |
| New shared hook | New file in `src/hooks/` |
| Data-layer change (mock ↔ real, new backend URL behavior) | Changes in `src/configs/app.config.ts` |
| Feature anatomy change (new nesting pattern) | New sub-folder pattern under an existing `src/features/<Name>/` |

Only process sections affected by what actually changed. Do not rewrite sections that weren't touched.

---

## Step 2 — Read the source of truth

For each affected section, read the relevant source files **before** writing anything:

| Section to update | Read these files |
|---|---|
| Stack / Tech Stack (README) | `package.json` — `dependencies` + `devDependencies` |
| Setup / Commands | `package.json` `scripts` |
| Architecture / Architecture Overview | Top-level `src/` folders (list them with Glob: `@types`, `auth`, `components`, `configs`, `core`, `infrastructure`, `domain`, `features`, `hooks`, `locales`, `routing`, `store`, `utils`, `kit`) |
| Feature Anatomy | The new/changed `src/features/<Name>/` folder — `index.tsx`, `hooks/index.ts`, `interfaces/index.ts`, `sections/` |
| HTTP / API Layer | `src/infrastructure/api/*.ts`, `src/configs/endpoint.config.ts`, `src/core/index.ts` |
| Data Layer | `src/configs/app.config.ts` (`enableMock` flag), whether `MockApiClient` exists under `src/infrastructure/http/client/` |
| Real-time Notifications | `src/hooks/useNotificationHub.ts`, `src/store/notificationStore.ts` |
| Adding a Feature / Adding a New Page | Cross-check the actual steps taken against `routes.config.ts`, `src/configs/navigation.config.ts`, `src/configs/navigation-icon.config.tsx` |
| Feature Flags / Feature Registry | `src/configs/features.config.ts`, `src/configs/featureKeys.ts`, `src/components/ComingSoon/`, `src/components/FeatureGuard/`, `src/hooks/useMePolicy.ts` |
| Rules (mandatory) | Only touch if the user explicitly states a new mandatory rule — never infer one from a diff |

Never infer content from the diff alone — always read the actual files to get accurate names, paths, and shapes.

---

## Step 3 — Identify required updates

For each affected section, state clearly what needs to change:

```
Sections requiring update:
─────────────────────────────────────────────────────────
README.md
  § Stack → add react-pdf ^7.x
  § Architecture → no change (no new top-level src/ folder)

CLAUDE.md
  § Architecture Overview → add `src/hooks/` (shared hooks: useNotificationHub, ...)
  § Feature Anatomy → add "reports" to the grouped-domains bullet list
─────────────────────────────────────────────────────────
```

**Do NOT write anything yet.** Ask for confirmation:

> "I'll update the sections above. Reply **yes** to proceed, **no** to cancel, or describe adjustments."

Wait for explicit approval before Step 4.

---

## Step 4 — Apply updates

After approval, update each section precisely. Rules:

### General rules
- Edit only the specific section — never rewrite surrounding content
- Preserve all existing formatting, table column order, and code block styles
- For trees/lists: add new entries in the same order things appear on disk (alphabetical within a directory listing)
- Don't add a new top-level `## ` section unless the user explicitly asked for one — prefer folding new content into an existing section

### README.md — section-specific rules

**§ Stack**
- One bullet per major dependency or dependency group, not every `package.json` entry
- Version comes from `package.json` — read it exactly, keep the `^` prefix as-is

**§ Setup**
- Only touch if `package.json` scripts changed (new script, renamed script)

**§ Architecture**
- Mirror `CLAUDE.md`'s Architecture Overview tree but keep it terser (one line per top-level folder, no sub-bullets)

**§ Adding a Feature**
- Keep this numbered list in lockstep with `CLAUDE.md`'s "Adding a New Page" section — same steps, same order

### CLAUDE.md — section-specific rules

**§ Commands**
- Row per `package.json` script that a developer actually runs day-to-day — read `scripts` block exactly

**§ Architecture Overview**
- One line per top-level `src/` folder — add new folders, don't reorder existing ones
- If `src/domain/mock/` or any other dead code gets deleted, remove the note that flags it as orphaned

**§ Feature Anatomy**
- Don't touch the base 4-line structure block unless the pattern itself changes for *all* features
- Add a bullet to "Multi-page domains" only when a genuinely new nested/grouped pattern appears (a new `create/edit/details` trio, or a new grouped domain like `account/*`)

**§ HTTP / API Layer**
- Update the DTO/function naming convention line only if the actual convention changes (currently `api[Verb][Resource]`)
- Don't enumerate individual endpoints here — that belongs in the code, not CLAUDE.md

**§ Data Layer**
- Flip this section only if `enableMock` changes, `MockApiClient` reappears, or the dashboard becomes wired to a real endpoint (in which case, remove the "one exception" sentence)

**§ Real-time Notifications**
- Update only if the SignalR hub wiring, event names, or store shape actually changes

**§ Adding a New Page**
- Keep in lockstep with README's "Adding a Feature" — same steps, same order

**§ Rules (mandatory)**
- Only add/remove a bullet when the user explicitly states a new mandatory rule — never infer one from a diff

---

## Step 5 — Report what was changed

After writing, print a concise summary:

```
Docs updated:

README.md
  ✓ Stack — added react-pdf ^7.1.0

CLAUDE.md
  ✓ Architecture Overview — added src/hooks/ (shared hooks)
  ✓ Feature Anatomy — added "reports" to grouped-domains bullet
```

---

## Quick section locator

Use these anchors to find sections fast when editing:

| Section | File | Heading to search for |
|---|---|---|
| Stack | README.md | `## Stack` |
| Setup | README.md | `## Setup` |
| Architecture | README.md | `## Architecture` |
| Adding a Feature | README.md | `## Adding a Feature` |
| Commands | CLAUDE.md | `## Commands` |
| Path Alias | CLAUDE.md | `## Path Alias` |
| Architecture Overview | CLAUDE.md | `## Architecture Overview` |
| Feature Anatomy | CLAUDE.md | `## Feature Anatomy` |
| HTTP / API Layer | CLAUDE.md | `## HTTP / API Layer` |
| Data Layer | CLAUDE.md | `## Data Layer` |
| Real-time Notifications | CLAUDE.md | `## Real-time Notifications` |
| Adding a New Page | CLAUDE.md | `## Adding a New Page` |
| Rules (mandatory) | CLAUDE.md | `## Rules (mandatory)` |

Both files live in `Core.Client/`: `Core.Client/README.md` and `Core.Client/CLAUDE.md`. This skill edits files only; committing is git-chunk-commits (explicit paths).
