---
name: docs-sync
description: Updates README.md and CLAUDE.md to reflect the current state of the codebase. Run after any change — new feature, new endpoint, new entity, new config key, new test, new package, or completed roadmap phase. Triggers on phrases like "update the docs", "update readme", "sync the docs", "update claude.md", "docs are out of date", "reflect the changes in the readme", "update documentation", or "keep docs in sync".
---

# Docs Sync

Keeps `README.md` and `CLAUDE.md` accurate after code changes. Reads the actual codebase — never guesses or halluculates content.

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

Only process sections affected by what actually changed. Do not rewrite sections that weren't touched.

---

## Step 2 — Read the source of truth

For each affected section, read the relevant source files **before** writing anything:

| Section to update | Read these files |
|---|---|
| API Endpoints (README + CLAUDE.md) | All `Core.Api/Controllers/*.cs` — scan `[HttpGet]`, `[HttpPost]`, `[HttpPut]`, `[HttpDelete]` attributes + `[Authorize]` policies |
| Domain Model | `Core.Domain/Identity/*.cs`, `Core.Domain/Audit/*.cs`, `Core.Domain/Common/*.cs` |
| Permission Catalog | `Core.Domain/Identity/PermissionCatalog.cs` |
| Tech Stack & Libraries | All `*.csproj` files — extract `<PackageReference>` entries |
| Configuration Reference | `Core.Api/appsettings.json` + all `*Options.cs` files |
| Project Structure | File system — `Core.Api/`, `Core.Application/`, `Core.Infrastructure/`, `Core.Domain/`, `Core.Test/` |
| DI Composition (CLAUDE.md) | `Core.Application/DependencyInjection.cs`, `Core.Infrastructure/DependencyInjection.cs` |
| Test classes | All `Core.Test/*Tests.cs` files |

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
- Group entities under their aggregate (Tenant → User, etc.)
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
- When a phase is completed, change `—` to `✅ Done`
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

Both files live at the repo root: `README.md` and `CLAUDE.md`.
