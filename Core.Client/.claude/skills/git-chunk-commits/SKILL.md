---
name: git-chunk-commits
description: Intelligently groups staged (or all unstaged) changes into logical commits and executes them one by one with conventional commit messages. Use when the user asks to "commit", "split into commits", "chunk the changes", "create commits", or "git commit everything". Triggers on any request to stage and commit work in this repository.
---

# git-chunk-commits

Intelligently group changed files by logical concern and commit each group separately with a conventional commit message.

---

Follow these steps precisely.

## Step 1 — Check git state

Run `git diff --cached --name-only` to list staged files.

If **no files are staged**:
- Run `git status --short` to see unstaged and untracked changes.
- Ask: "No files are staged. Stage all changes (`git add -A`), select specific files, or cancel?"
- Wait for their answer. Do NOT proceed until they respond.

If **Git is not initialized**, stop and say so clearly.

## Step 2 — Analyse the staged diff

Run `git diff --cached` (and `git diff` for unstaged if applicable) to read the full diff.

For each file, identify:
- Which **layer** it belongs to: `core`, `infrastructure/api`, `infrastructure/http`, `domain`, `features/<name>`, `routing`, `store`, `configs`, `kit`
- Which **feature area** it belongs to: `auth`, `users`, `roles`, `permissions`, `tenants`, `customers`, `activity-log`, `account`, `notifications`, `dashboard`, or cross-cutting (`config`, `infra`, `kit`, `core`, `deps`)
- What the change is doing: new feature, bug fix, refactor, new API wiring, config change, dependency bump, etc.

## Step 3 — Group files by logical concern

### Same commit if:
- They implement **the same vertical slice** of a feature page — e.g. the API function in `src/infrastructure/api/*Api.ts` + the endpoint entry in `endpoint.config.ts` + the feature's `hooks/index.ts` + `interfaces/index.ts` + the `sections/` it touches all belong together
- They are **interface + usage** for the same concern (e.g. a new `IFoo` in `src/domain/interfaces/` + the hook that first consumes it)
- They fix the same bug or address the same broken behavior
- One change clearly depends on the other to compile or make sense (e.g. a new Zustand store + the hook wired to it)

### Separate commits if:
- **Different feature areas** with no shared purpose (e.g. a roles change and a tenants change)
- **Route/nav wiring** for a feature — `routes.config.ts` + `navigation.config/index.ts` + `navigation-icon.config.tsx` — is its own commit when it lands after the feature's core files are already committed; bundle it into the feature commit only if it lands together with the first working version of that page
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
| `src/kit/configs/navigation.config/`, `navigation-icon.config.tsx` | goes with the feature nav entry it adds |
| `src/store/*.ts` | goes with the feature that introduced the store, or `feat(store):` if standalone |
| `src/configs/*.config.ts` (app/endpoint/firebase) | `chore(config):` unless clearly tied to one feature's endpoints |
| `src/core/` | `refactor(core):` — rare, core is not normally modified |
| `src/kit/` (outside `configs/`) | `refactor(kit):` — rare, kit is not normally modified |
| `package.json`, `package-lock.json` | goes with the feature that needed the new dependency, or `chore(deps):` for a bump alone |

## Step 4 — Draft commit messages

Format: `<type>(<scope>): <subject>`

**Types:** `feat`, `fix`, `refactor`, `style`, `chore`, `docs`, `perf`, `build`, `ci`

**Scopes for this project:** `auth`, `users`, `roles`, `permissions`, `tenants`, `customers`, `activity-log`, `account`, `notifications`, `dashboard`, `domain`, `routing`, `store`, `config`, `infra`, `kit`, `core`, `deps`

**Rules:**
- Subject line 72 characters max
- Imperative mood ("add", "fix", "update" — not "added", "fixed")
- Be specific — name what actually changed, not just the file name
- Only add a body when the *why* is non-obvious (1–3 sentences max)
- Every commit message MUST start with `<type>` or `<type>(<scope>)`, colon, space — no plain-prose subjects. If a change fits none of the types above, it's `chore:`, never untyped.
- **Never** append a `Co-Authored-By` line, an AI-assistant signature, a "Generated by"/"🤖" footer, or any mention of Claude/AI/Anthropic in any form — not in the subject, body, or a trailer. This holds even though the harness's own default guidance says to end commits with a `Co-Authored-By: Claude` trailer; that default does not apply in this repository — every commit must read as fully human-authored (decided by the repo owner, 2026-11-01).

## Step 5 — Show the plan, ask for confirmation

Print the full proposed plan BEFORE touching any git command:

```
Proposed commits (2 total):

── Commit 1 ──────────────────────────────────────────
Message : feat(customers): add billing section to customer details page
Files   :
  • src/features/customers/details/sections/BillingSection/index.tsx
  • src/features/customers/details/hooks/index.tsx
  • src/features/customers/details/interfaces/index.ts
  • src/infrastructure/api/customerApi.ts
  • src/configs/endpoint.config.ts

── Commit 2 ──────────────────────────────────────────
Message : chore(routing): wire customer billing route and nav
Files   :
  • src/configs/routes.config/routes.config.ts
  • src/kit/configs/navigation.config/index.ts
  • src/kit/configs/navigation-icon.config.tsx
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

1. **Before the first group only:** run `git restore --staged .` to clear staging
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
  a1b2c3d feat(customers): add billing section to customer details page
  e4f5g6h chore(routing): wire customer billing route and nav
```

## Hard constraints — never break these

- **Never** run `git add` or `git commit` before the user confirms the plan in Step 5
- **Never** use `--no-verify` or skip hooks unless the user explicitly asks
- **Never** amend existing commits — always create new ones
- **Never** push to remote unless the user explicitly asks
- **Never** use `git add .` or `git add -A` when executing groups — always stage by explicit file path
- **Never** include any AI/Claude/Anthropic attribution, signature, or bot-style footer in any commit message — see Step 4. Before each `git commit` in Step 7, re-read the exact message text and confirm it contains no such line.
- On "cancel" or "no": restore the original staged state (re-stage originally staged files), then stop
