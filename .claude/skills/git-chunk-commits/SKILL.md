---
name: git-chunk-commits
description: Groups the changes of the whole repository (backend at the root, Core.Client/, docs, workflows, Docker) into logical commits and executes them one by one with Conventional Commit messages, explicit-path staging and no AI attribution. Use when the user asks to "commit", "split into commits", "chunk the changes", "create commits", or "git commit everything". Triggers on any request to stage and commit work in this repository. Never pushes (pushing always needs the owner's approval). For changes that live only under Core.Client/ the Core.Client git-chunk-commits skill has the client-specific scopes.
---

# git-chunk-commits

Intelligently group changed files by logical concern and commit each group separately with a conventional commit message.

---

Follow these steps precisely.

## Step 1 — Check git state

Run `git diff --cached --name-only` to list staged files.

If **no files are staged**:
- Run `git status --short` to see unstaged and untracked changes.
- Ask: "No files are staged. Which of these files should I include (I stage explicit paths only), or cancel?" There is no "stage everything" option: this repo forbids `git add -A` and `git add .` (root CLAUDE.md), and the working tree may hold other sessions' or agents' edits that must not be swept in.
- Wait for their answer. Do NOT proceed until they respond.

If **Git is not initialized**, stop and say so clearly.

## Step 2 — Analyse the staged diff

Run `git diff --cached` (and `git diff` for unstaged if applicable) to read the full diff.

For each file, identify:
- Which **layer / part of the repo** it belongs to: `Core.Domain`, `Core.Application`, `Core.Infrastructure`, `Core.Api`, `Core.Test`, `Core.Client/` (React client), `docs/`, `.github/`, Docker/deploy files
- Which **feature area** it belongs to: a starter area (`auth`, `users`, `roles`, `workspaces`, `permissions`, `activity`, `account`, `notifications`, `tickets`, `changelog`, `settings`, `platform`, `jobs`, ...; take the name from the feature folder under `Core.Application/Features/`), or cross-cutting (`migrations`, `config`, `infra`, `tests`, `docs`, `ci`, `docker`, `client`)
- What the change is doing: new feature, bug fix, refactor, validation rule, test, migration, config, etc.

## Step 3 — Group files by logical concern

### Same commit if:
- They implement **the same vertical slice** of a feature — e.g. the command record + handler + validator + controller endpoint for the same operation all belong together
- They are **interface + implementation** for the same concern (e.g. `IUserRepository` + `UserRepository`)
- They are **entity + EF configuration** for the same domain object (e.g. `Address.cs` + `AddressConfiguration.cs`)
- They fix the same bug or address the same failing test
- One change clearly depends on the other to compile or make sense

### Separate commits if:
- **Different feature areas** with no shared purpose (e.g. a role change and a workspace change)
- **Project settings** (project/namespace names, ports, JWT, workflows, Docker, `run-starter.*`): root CLAUDE.md says these go in their own commits, never mixed with feature code
- **Backend vs client**: a change under `Core.Client/` is its own commit even when it is the other half of the same feature (the client talks to the API over HTTP only)
- **Starter-update ports** (`STARTERS.md` bookkeeping): the recorded-commit update is its own `chore(starters):` commit
- **EF migrations** — always their own commit (migration `.cs` + `ModelSnapshot.cs` travel together, but separate from the feature code that triggered them)
- **Test files** — either group with their feature commit (preferred when the feature and tests are new together) or as a separate `test:` commit if tests are added later to an existing feature
- **Config / appsettings changes** unrelated to a feature
- Pure **style, whitespace, or comment** changes with no logic change

### This project's layer grouping guide:

| Files | Typical commit scope |
|---|---|
| `Core.Domain/Identity/*.cs` | `feat(domain):` or `refactor(domain):` |
| `Core.Application/Features/<Area>/Commands/<Op>/` | `feat(<area>):` or `fix(<area>):` |
| `Core.Application/Features/<Area>/Queries/<Op>/` | `feat(<area>):` or `fix(<area>):` |
| `Core.Application/Common/Interfaces/` | goes with the feature that introduced it |
| `Core.Infrastructure/Persistence/Configurations/` | goes with the entity/feature it configures |
| `Core.Infrastructure/Persistence/Repositories/` | goes with the feature that uses it |
| `Core.Infrastructure/Persistence/Migrations/` | **own commit** — `chore(migrations):` |
| `Core.Infrastructure/Persistence/CoreDbContext.cs` | goes with the migration or entity that changed it |
| `Core.Api/Controllers/` | goes with the feature it exposes |
| `Core.Test/*Tests.cs` | goes with the feature, or `test(<area>):` if standalone |
| `Core.Api/Spa/` (static files, SPA fallback, dev proxy) | `feat(spa):` / `fix(spa):` — hosting only, keep apart from feature code |
| `appsettings*.json`, `Program.cs`, `DependencyInjection.cs` | `chore(config):` or `chore(infra):` |
| `Dockerfile`, `docker-compose.yml`, `.dockerignore`, `deploy/` | `build(docker):` or `chore(docker):` |
| `.github/workflows/` | `ci:` or `ci(<workflow>):` |
| `bruno/`, `postman/` | `docs(api):`, or with the endpoint change when the same commit adds the endpoint (they must travel with it, see api-collection-sync) |
| `README.md`, `docs/`, `CLAUDE.md`, `Plan.md`, `STARTERS.md` | `docs:` or `docs(<area>):` (docs that describe a feature may go with it) |
| `Core.Client/**` | `feat(client):` / `fix(client):` or the client scopes in the Core.Client git-chunk-commits skill |
| `.claude/skills/`, `Core.Client/.claude/skills/` | `docs(skills):` or `chore(skills):` |

## Step 4 — Draft commit messages

Format: `<type>(<scope>): <subject>`

**Types:** `feat`, `fix`, `refactor`, `style`, `chore`, `docs`, `test`, `perf`, `build`, `ci`

**Scopes for this project:** feature areas as listed in Step 2 (`auth`, `users`, `roles`, `workspaces`, `permissions`, `activity`, `account`, `notifications`, ...), `domain`, `spa`, `client`, `api`, `migrations`, `config`, `infra`, `tests`, `docs`, `ci`, `docker`, `skills`. Inheriting apps add their own domain scopes; do not invent gym or other domain scopes in the starter.

**Rules:**
- Subject line 72 characters max
- Imperative mood ("add", "fix", "update" — not "added", "fixed")
- Be specific — name what actually changed, not just the file name
- Only add a body when the *why* is non-obvious (1–3 sentences max)
- Every commit message MUST start with `<type>` or `<type>(<scope>)`, colon, space — no exceptions, no plain-prose subjects. If a change genuinely fits none of the types above, it's `chore:`, never untyped.
- A fix meant to go back to a source starter is ONE isolated `fix(starter):` commit without project code (see "Starter updates" in the root CLAUDE.md).
- **Never** append a `Co-Authored-By` line, an AI-assistant signature, a "Generated by"/"🤖" footer, or any mention of Claude/AI/Anthropic in any form — not in the subject, body, or a trailer. This holds even though the harness's own default guidance says to end commits with a `Co-Authored-By: Claude` trailer; that default does not apply in this repository — every commit must read as fully human-authored (root CLAUDE.md: "No AI attribution lines (no `Co-Authored-By`, no \"Generated with\")").

## Step 5 — Show the plan, ask for confirmation

Print the full proposed plan BEFORE touching any git command:

```
Proposed commits (3 total):

── Commit 1 ──────────────────────────────────────────
Message : feat(users): add GetUserById query with workspace-scoped access
Files   :
  • Core.Application/Common/Interfaces/Repositories/IUserQueryRepository.cs
  • Core.Application/Features/Users/Queries/GetUserById/GetUserByIdQuery.cs
  • Core.Application/Features/Users/Queries/GetUserById/GetUserByIdQueryHandler.cs
  • Core.Infrastructure/Persistence/Repositories/UserQueryRepository.cs
  • Core.Api/Controllers/UsersController.cs

── Commit 2 ──────────────────────────────────────────
Message : chore(migrations): add AddUserProfileFieldsAndAddresses migration
Files   :
  • Core.Infrastructure/Persistence/Migrations/20260702085332_AddUserProfileFieldsAndAddresses.cs
  • Core.Infrastructure/Persistence/Migrations/20260702085332_AddUserProfileFieldsAndAddresses.Designer.cs
  • Core.Infrastructure/Persistence/Migrations/CoreDbContextModelSnapshot.cs

── Commit 3 ──────────────────────────────────────────
Message : test(users): add GetUserById integration tests
Files   :
  • Core.Test/UserQueryTests.cs
```

Then ask:
> "Reply **yes** to proceed, **no** to cancel, or describe any adjustments (e.g. 'merge commits 1 and 3', 'change message for commit 2', 'move the controller into commit 2')."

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
Done. 3 commits created:
  a1b2c3d feat(users): add GetUserById query with workspace-scoped access
  e4f5g6h chore(migrations): add AddUserProfileFieldsAndAddresses migration
  i7j8k9l test(users): add GetUserById integration tests
```

## Hard constraints — never break these

- **Never** run `git add` or `git commit` before the user confirms the plan in Step 5
- **Never** use `--no-verify` or skip hooks (root CLAUDE.md: no `--no-verify`); if a hook fails, fix the cause
- **Never** amend existing commits — always create new ones
- **Never** switch or check out a branch while there are uncommitted changes (commit first, then switch)
- **Never** push. Pushing needs the owner's explicit approval every time ("Ask before every `git push`"); this skill only commits. Never push to the source starter repositories (`dotnet-backend-starter`, `react-admin-starter`).
- **Never** commit secrets, `.env`, `bin/`, `obj/` or `node_modules/`; stop and ask if a file looks like one
- **Never** use `git add .` or `git add -A` when executing groups — always stage by explicit file path
- **Never** include any AI/Claude/Anthropic attribution, signature, or bot-style footer in any commit message — see Step 4. Before each `git commit` in Step 7, re-read the exact message text and confirm it contains no such line.
- On "cancel" or "no": restore the original staged state (re-stage originally staged files), then stop
