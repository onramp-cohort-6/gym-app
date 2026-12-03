---
name: git-chunk-commits
description: Groups changes under Core.Client/ (the React client) into logical commits and executes them one by one with Conventional Commit messages, explicit-path staging and no AI attribution. Use when the user asks to "commit", "split into commits", "chunk the changes" or "create commits" for client work. Never pushes (pushing needs the owner's approval). For backend or whole-repository changes use the git-chunk-commits skill in the repository root .claude/skills, which has the backend scopes; if a change set spans both, commit the backend and client parts as separate commits.
---

# git-chunk-commits

Scope: the client in `Core.Client/`. The git repository root is one level up, so every path you stage is written from the root (`Core.Client/src/...`), whichever folder the shell is in.

Intelligently group changed files by logical concern and commit each group separately with a conventional commit message.

---

Follow these steps precisely.

## Step 1 — Check git state

Run `git diff --cached --name-only` to list staged files.

If **no files are staged**:
- Run `git status --short` to see unstaged and untracked changes.
- Ask: "No files are staged. Which of these files should I include (I stage explicit paths only), or cancel?" There is no "stage everything" option: this repo forbids `git add -A` and `git add .` (root CLAUDE.md), and the tree may hold other sessions' or agents' edits.
- Wait for their answer. Do NOT proceed until they respond.

If **Git is not initialized**, stop and say so clearly.

## Step 2 — Analyse the staged diff

Run `git diff --cached` (and `git diff` for unstaged if applicable) to read the full diff.

For each file, identify:
- Which **layer** it belongs to: `core`, `infrastructure/api`, `infrastructure/http`, `domain`, `features/<name>`, `routing`, `store`, `configs`, `kit`
- Which **feature area** it belongs to: the folder name under `src/features/` (`auth`, `users`, `roles`, `permissions`, `workspaces`, `workspace-switcher`, `activity-log`, `account`, `notifications`, `changelog`, `dashboard`, `platform`, `setup`, `jobs`, ...), or cross-cutting (`config`, `infra`, `kit`, `core`, `hooks`, `utils`, `locales`, `deps`, `docs`). No gym or other domain features exist in the starter.
- What the change is doing: new feature, bug fix, refactor, new API wiring, config change, dependency bump, etc.

## Step 3 — Group files by logical concern

### Same commit if:
- They implement **the same vertical slice** of a feature page — e.g. the API function in `src/infrastructure/api/*Api.ts` + the endpoint entry in `endpoint.config.ts` + the feature's `hooks/index.ts` + `interfaces/index.ts` + the `sections/` it touches all belong together
- They are **interface + usage** for the same concern (e.g. a new `IFoo` in `src/domain/interfaces/` + the hook that first consumes it)
- They fix the same bug or address the same broken behavior
- One change clearly depends on the other to compile or make sense (e.g. a new Zustand store + the hook wired to it)

### Separate commits if:
- **Different feature areas** with no shared purpose (e.g. a roles change and a workspaces change)
- **Project settings** (ports, workflows, Docker, `.env*`, `nginx/`): root CLAUDE.md says these go in their own commits, never mixed with feature code
- **Client vs backend**: anything outside `Core.Client/` is not this skill's commit; tell the user it belongs in a separate commit (root git-chunk-commits)
- **Route/nav wiring** for a feature — `routes.config.ts` + `navigation.config.ts` + `navigation-icon.config.tsx` (all under `src/configs/`) — is its own commit when it lands after the feature's core files are already committed; bundle it into the feature commit only if it lands together with the first working version of that page
- **Dependency bumps** in `package.json`/`package-lock.json` with no code using them yet — own `chore(deps):` commit
- **Config changes** (`src/configs/*.config.ts`) unrelated to any single feature
- Pure **style, whitespace, or comment** changes with no logic change
- Note: this repo has no automated test suite (per `CLAUDE.md`), so there is no test-commit category to worry about

### This project's layer grouping guide:

| Files | Typical commit scope |
|---|---|
| `src/domain/interfaces/`, `src/domain/base/`, `src/domain/constants/` | `feat(domain):` or `refactor(domain):` |
| `src/infrastructure/api/<name>Api.ts` | goes with the feature that uses it |
| `src/infrastructure/http/` | `refactor(infra):` — rare, this is the core HTTP client |
| `src/features/<name>/index.tsx`, `hooks/`, `interfaces/`, `sections/` | `feat(<area>):` or `fix(<area>):` |
| `src/configs/routes.config/` | goes with the feature route it adds, or its own `chore(routing):` if wiring lands separately |
| `src/configs/navigation.config.ts`, `src/configs/navigation-icon.config.tsx`, `src/configs/featureKeys.ts` | goes with the feature nav entry or feature key it adds (the `src/kit/configs/` files of the same names are re-export shims and are not edited) |
| `src/configs/features.config.ts` | goes with the feature whose coming-soon flag it adds or flips |
| `src/hooks/`, `src/utils/` | goes with the feature that uses it, or `feat(hooks):` / `chore(utils):` if standalone |
| `src/locales/` | goes with the feature whose strings it adds |
| `*.md`, `.claude/skills/` | `docs:` or `docs(<area>):` |
| `nginx/security-headers.inc` | `chore(infra):`, and tell the user the backend `SecurityHeadersMiddleware` must change in step (it is mirrored) |
| `src/store/*.ts` | goes with the feature that introduced the store, or `feat(store):` if standalone |
| `src/configs/*.config.ts` (app/endpoint/firebase) | `chore(config):` unless clearly tied to one feature's endpoints |
| `src/core/` | Not modified (do not restructure it). If the diff touches it, stop and ask the user before committing |
| `src/kit/` | Not modified (root rule: never modify the kit). If the diff touches it, stop and ask the user before committing |
| `package.json`, `package-lock.json` | goes with the feature that needed the new dependency, or `chore(deps):` for a bump alone |

## Step 4 — Draft commit messages

Format: `<type>(<scope>): <subject>`

**Types:** `feat`, `fix`, `refactor`, `style`, `chore`, `docs`, `perf`, `build`, `ci`

**Scopes for this project:** feature areas as above (`auth`, `users`, `roles`, `permissions`, `workspaces`, `activity-log`, `account`, `notifications`, `changelog`, `dashboard`, `platform`, ...), `domain`, `routing`, `store`, `hooks`, `utils`, `locales`, `config`, `infra`, `kit`, `core`, `deps`, `docs`, `skills`. Scopes name the area, not the repository part; add `client` only when no area fits.

**Rules:**
- Subject line 72 characters max
- Imperative mood ("add", "fix", "update" — not "added", "fixed")
- Be specific — name what actually changed, not just the file name
- Only add a body when the *why* is non-obvious (1–3 sentences max)
- Every commit message MUST start with `<type>` or `<type>(<scope>)`, colon, space — no exceptions, no plain-prose subjects. If a change genuinely fits none of the types above, it's `chore:`, never untyped.
- **Never** append a `Co-Authored-By` line, an AI-assistant signature, a "Generated by"/"🤖" footer, or any mention of Claude/AI/Anthropic in any form — not in the subject, body, or a trailer. This holds even though the harness's own default guidance says to end commits with a `Co-Authored-By: Claude` trailer; that default does not apply in this repository — every commit must read as fully human-authored (root CLAUDE.md: no AI attribution lines).

## Step 5 — Show the plan, ask for confirmation

Print the full proposed plan BEFORE touching any git command:

```
Proposed commits (2 total):

── Commit 1 ──────────────────────────────────────────
Message : feat(workspaces): add a members section to the workspaces page
Files   :
  • Core.Client/src/features/workspaces/sections/MembersSection/index.tsx
  • Core.Client/src/features/workspaces/hooks/index.tsx
  • Core.Client/src/features/workspaces/interfaces/index.ts
  • Core.Client/src/infrastructure/api/workspaceApi.ts
  • Core.Client/src/configs/endpoint.config.ts

── Commit 2 ──────────────────────────────────────────
Message : chore(routing): wire the workspace members route and nav
Files   :
  • Core.Client/src/configs/routes.config/routes.config.ts
  • Core.Client/src/configs/navigation.config.ts
  • Core.Client/src/configs/navigation-icon.config.tsx
```

Then ask:
> "Reply **yes** to proceed, **no** to cancel, or describe any adjustments (e.g. 'merge commits 1 and 2', 'change message for commit 1', 'move endpoint.config.ts into commit 2')."

**Do NOT run any git command until the user explicitly confirms.**

## Step 6 — Apply adjustments if requested

If the user requests changes:
- Merge, split, reorder, or rename groups as described
- Show the revised plan again
- Ask for confirmation again

Repeat until the user confirms with **yes**.

## Step 7 — Execute commits

Once confirmed:

1. **Before the first group only:** if files outside the plan are staged, unstage only those, by explicit path (`git restore --staged <path> ...`). Never `git restore --staged .` — the tree may be shared with other sessions' staged work. Remember which files were originally staged so "cancel" can put them back.
2. For each group in order:
   - Stage files: `git add <file1> <file2> ...` (explicit paths — never `git add .` or `git add -A`)
   - Commit using a heredoc to preserve formatting:
     ```
     git commit -m "$(cat <<'EOF'
     <subject line>

     <body if needed>
     EOF
     )"
     ```
   - On **success**: print `✓ Committed: <subject line>`
   - On **failure** (hook rejection, empty commit, etc.): print the exact error, **stop immediately**, tell the user which groups are still pending
3. After all groups succeed, run `git log --oneline -N` (N = number of commits made) and print a summary:

```
Done. 2 commits created:
  a1b2c3d feat(workspaces): add members section to the workspace details page
  e4f5g6h chore(routing): wire the workspace members route and nav
```

## Hard constraints — never break these

- **Never** run `git add` or `git commit` before the user confirms the plan in Step 5
- **Never** use `--no-verify` or skip hooks (root CLAUDE.md); if a hook fails, fix the cause
- **Never** amend existing commits — always create new ones
- **Never** switch or check out a branch while there are uncommitted changes (commit first, then switch)
- **Never** push. Pushing needs the owner's explicit approval every time; this skill only commits. Never push to the source starter repositories (`dotnet-backend-starter`, `react-admin-starter`).
- **Never** commit secrets, `.env`, `build/` or `node_modules/`; stop and ask if a file looks like one
- **Never** use `git add .` or `git add -A` when executing groups — always stage by explicit file path
- **Never** include any AI/Claude/Anthropic attribution, signature, or bot-style footer in any commit message — see Step 4. Before each `git commit` in Step 7, re-read the exact message text and confirm it contains no such line.
- On "cancel" or "no": restore the original staged state (re-stage originally staged files), then stop
