---
name: docs-sync
description: Updates the backend prose docs (docs/backend/README.md and docs/backend/CLAUDE.md) and, when run, layout or rules changed, the root README.md and CLAUDE.md, to reflect the current state of the .NET backend. Edits only documentation, and only after the user approves the list of sections. Run after any backend change — new feature, new endpoint, new entity, new config key, new test, new package, or completed roadmap phase. Not for the React client docs (use the docs-sync skill under Core.Client/.claude/skills) and not for the Bruno/Postman collections (use api-collection-sync); docs-api-sync runs these in order. Triggers on phrases like "update the docs", "update readme", "sync the docs", "update claude.md", "docs are out of date", "reflect the changes in the readme", "update documentation", or "keep docs in sync".
---

# Docs Sync

Keeps the backend docs accurate after code changes. Reads the actual codebase — never guesses or hallucinates content.

## Which files this skill edits

| File | What it is | Edited by this skill |
|---|---|---|
| `docs/backend/README.md` | Backend starter README (endpoints reference, domain model, tech stack, project structure, configuration reference, testing, ...). Every "README" section named below means this file. | Yes |
| `docs/backend/CLAUDE.md` | Authoritative backend guide for Claude (architecture, endpoints table, domain model, DI composition, configuration keys, roadmap). Every "CLAUDE.md" section named below means this file. | Yes |
| `README.md` (repo root) | Run / publish / Docker / verify for the one-app repository | Only when the run commands, ports, Docker or publish flow changed |
| `CLAUDE.md` (repo root) | Project rules for this repository (layout, hosting, rules, commands) | Only when the owner asks or the layout/commands changed; never add or reword a rule on your own |
| `STARTERS.md` | Which starter commit this code came from and the deliberate differences | Only to record a starter update or a new starter-file change, never otherwise |
| `Core.Client/` docs and `Core.Client/CLAUDE.md` | React client | No (Core.Client docs-sync skill) |

Where a section name below says README or CLAUDE.md, it means the `docs/backend/` file. Inheriting-app rule: features listed in the Delivery Roadmap stay "Coming soon" until their phase ships; do not document them as working and do not add endpoints or collections ahead of the phase. When a phase lands, update both docs and the Bruno/Postman collections in the same change (api-collection-sync).

---

## Step 1 — Understand what changed

Run `git diff HEAD` to see all uncommitted changes. If changes are staged, also run `git diff --cached`. If the user describes the change verbally (e.g. "I added a GetUserById endpoint"), use that as the signal too.

From the diff, build a change inventory:

| Changed area | Files that signal it |
|---|---|
| New API endpoint | New action in `Core.Api/Controllers/*.cs` |
| New entity or field | Changes in `Core.Domain/` |
| New permission | Changes in `PermissionCatalog.cs` |
| New config key | Changes in `appsettings*.json` or new `*Options.cs` |
| New NuGet package | Changes in `*.csproj` |
| New feature folder | New path under `Core.Application/Features/` |
| New test class | New `*Tests.cs` in `Core.Test/` |
| Roadmap phase completed | User says so, or a large feature landed |
| New DI registration | Changes in `DependencyInjection.cs` |
| New infrastructure service | New file in `Core.Infrastructure/Identity/` or `FileStorage/` |
| New middleware | New file in `Core.Api/Middleware/` |
| Client hosting change | `Core.Api/Spa/`, `Core.Api/Core.Api.csproj` (SpaProxy / PublishClient), `Dockerfile`, `docker-compose.yml` — goes to the root README/CLAUDE.md and STARTERS.md |
| New CI / deploy workflow | `.github/workflows/` |

Only process sections affected by what actually changed. Do not rewrite sections that weren't touched.

---

## Step 2 — Read the source of truth

For each affected section, read the relevant source files **before** writing anything:

| Section to update | Read these files |
|---|---|
| API Endpoints (README + CLAUDE.md) | All `Core.Api/Controllers/*.cs` — scan `[HttpGet]`, `[HttpPost]`, `[HttpPut]`, `[HttpDelete]` attributes + `[Authorize]` policies |
| Domain Model | Every folder under `Core.Domain/` (Identity, Audit, Common, Changelog, ...); list it with Glob, do not rely on a fixed folder list |
| Permission Catalog | `Core.Domain/Identity/PermissionCatalog.cs` |
| Tech Stack & Libraries | All `*.csproj` files — extract `<PackageReference>` entries |
| Configuration Reference | `Core.Api/appsettings.json` + all `*Options.cs` files |
| Project Structure | File system — `Core.Api/`, `Core.Application/`, `Core.Infrastructure/`, `Core.Domain/`, `Core.Test/` |
| DI Composition (CLAUDE.md) | `Core.Application/DependencyInjection.cs`, `Core.Infrastructure/DependencyInjection.cs` |
| Test classes | All `Core.Test/*Tests.cs` files (and `Core.Test/Infrastructure/`) |
| Run / publish / Docker commands (root README.md) | `Core.Api/Properties/launchSettings.json`, `run-starter.*`, `Dockerfile`, `docker-compose.yml`, `.github/workflows/` |

Never infer content from the diff alone — always read the actual files to get accurate names, signatures, and routes.

---

## Step 3 — Identify required updates

For each affected section, state clearly what needs to change:

```
Sections requiring update:
─────────────────────────────────────────────────────────
README.md
  § API Endpoints Reference → add GET /users/{id} row to Users table
  § Domain Model → User entity has new Username, PhoneNumber, DateOfBirth fields
  § Project Structure → new GetUserById/ folder under Features/Users/Queries/

CLAUDE.md
  § API Endpoints table → add GET /api/v1/users/{id} row
  § Domain Model section → add new User fields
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
- For tables: add new rows in the same order as they appear in the code (e.g. endpoints grouped by controller)
- For lists: maintain alphabetical or logical order consistent with what's already there

### README.md — section-specific rules

**§ API Endpoints Reference**
- One row per controller action
- Columns: `Method | Route | Permission | Description` (Auth table has `Auth` column instead of Permission)
- Route values come from `[Route]` + `[Http*]` attributes — read them exactly
- Permission comes from `[Authorize(Policy = PermissionCatalog.Policies.X)]` — use the `x.y` dotted form (e.g. `users.read`)
- If no `[Authorize]`, use "Public" or "Authenticated" as appropriate

**§ Domain Model**
- Show all entity properties with their types and a `←` comment for non-obvious ones
- Group entities under their aggregate (Workspace → WorkspaceMembership, User, etc.; the tenant tree no longer exists)
- Permission Catalog table: one row per permission, `Name | What it allows`

**§ Tech Stack & Libraries**
- Group by: Runtime, Authentication & Security, Application Layer, Logging, File Handling, Testing
- Columns: `Package | Version | Purpose`
- Version comes from the `.csproj` — read it exactly

**§ Project Structure**
- Only add new files/folders to the tree — do not regenerate the entire tree
- Preserve existing comments (the `#` inline annotations)
- New test files go under the `Core.Test/` block

**§ Configuration Reference**
- The jsonc block shows the full config shape — add new keys in the correct section
- Keep comments consistent with the existing style

**§ Delivery Roadmap** (README does not have one — skip for README)

### CLAUDE.md — section-specific rules

**§ API Endpoints table**
- Columns: `Controller | Method | Route | Permission`
- Same data as README but tighter format — no Description column
- Group by controller, same order as README

**§ Domain Model section**
- Compact ASCII diagram — add new entities and fields inline
- Keep the `→` and `└──` tree notation consistent

**§ DI Composition**
- Two bullet points: `AddApplication()` and `AddInfrastructure()`
- List the key services registered — add new ones in the right bullet

**§ Delivery Roadmap**
- When a phase is completed, change its Status cell (`—` or `Partly`) to `Done` in the same style the other finished rows use
- Only change status if the user explicitly confirms a phase is done

---

## Step 5 — Report what was changed

After writing, print a concise summary:

```
Docs updated:

README.md
  ✓ API Endpoints — added GET /api/v1/users/{id} to Users table
  ✓ Domain Model — added Username, PhoneNumber, DateOfBirth to User entity
  ✓ Project Structure — added GetUserById/ folder entry

CLAUDE.md
  ✓ API Endpoints — added GET /api/v1/users/{id} row
  ✓ Domain Model — added new User fields
```

---

## Quick section locator

Use these anchors to find sections fast when editing:

| Section | File | Heading to search for |
|---|---|---|
| API endpoints | README.md | `## API Endpoints Reference` |
| Domain model | README.md | `## Domain Model` |
| Tech stack | README.md | `## Tech Stack & Libraries` |
| Project structure | README.md | `## Project Structure` |
| Config reference | README.md | `## Configuration Reference` |
| Roadmap | CLAUDE.md | `## Delivery Roadmap` |
| API endpoints | CLAUDE.md | `## API Endpoints` |
| Domain model | CLAUDE.md | `## Domain Model` |
| DI composition | CLAUDE.md | `## DI Composition` |
| Config keys | CLAUDE.md | `## Configuration Keys` |

The two main files live in `docs/backend/`; the root `README.md` and `CLAUDE.md` are the short repository-level files described at the top of this skill. Never use `git add -A`/`git add .` afterwards: this skill edits files, it does not commit (git-chunk-commits does, with explicit paths).
