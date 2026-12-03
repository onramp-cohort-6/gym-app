# Claude Code skills for this repository

Two skill folders, one repository:

- `.claude/skills/` (this folder, repository root): the .NET backend (`Core.*`) and repository-wide work (commits, rebases, releases).
- `Core.Client/.claude/skills/`: the React client. Same-named skills there are scoped to `Core.Client/` (run from that folder); the descriptions say so.

Facts every skill follows: backend at the repo root (`BackendStarter.slnx`), client in `Core.Client/`; API https 7125 / http 5121, Vite 5273; Conventional Commits with explicit paths (never `git add -A` / `git add .`), no AI attribution lines; branch from `development`, only `main`, `stage`, `development` are long-lived; ask before every `git push`, never deploy; do not run the full test suite while implementing (once, right before merging to `stage`); `dotnet ef` always with `--project Core.Infrastructure --startup-project Core.Api`; `Core.Client/src/kit` and `src/core` are never modified; no gym or other domain features in the starter.

## Index

Type: R = read-only (reports), E = edits files (after approval where noted), G = changes git state (history or tags).

### Backend and repository-wide (`.claude/skills/`)

| Skill | Type | What it does |
|---|---|---|
| `arch-audit` | R | 20-rule scan of the backend (Clean Architecture, CQRS, Result, performance, workspace model, UTC, client isolation) |
| `quality-audit` | R then E (tests, gated) | Combined entry: `arch-audit`, then `test-maintenance` |
| `test-maintenance` | E (Core.Test, only after approval) | Audits and extends the .NET integration tests |
| `security-audit` | R | Security review of the backend and its shipping files (vendored upstream skill) |
| `db-ops` | R health, backups write outside the repo, restore is destructive and confirmed | pg_dump / pg_restore / health for the dev, compose and (owner-approved) staging PostgreSQL |
| `docs-sync` | E (docs/backend, root docs) | Updates backend README/CLAUDE.md after approval |
| `api-collection-sync` | E (bruno/, postman/) | Regenerates the Bruno and Postman collections from the controllers |
| `docs-api-sync` | E | Combined entry: `docs-sync`, then `api-collection-sync` |
| `git-chunk-commits` | G (commits only, never pushes) | Groups changes into Conventional Commits after approval |
| `smart-rebase-to-stage` | G (rewrites history; push only on confirmation) | Rebases onto `stage` resolving conflicts by intent |
| `tag-release-logs` | G (tag, GitHub Release, changelog; each step confirmed) | Release chain: SemVer tag, release notes, in-app changelog seed |

### React client (`Core.Client/.claude/skills/`, run from `Core.Client/`)

| Skill | Type | What it does |
|---|---|---|
| `build-ops` | R | `tsc`, build, prettier, lint, env/config and mock-layer checks |
| `arch-audit` | R | 20-rule convention scan of the client (API layer, feature anatomy, coming-soon flags, feature switches) |
| `security-audit` | R | Security review of the client (vendored upstream skill) |
| `api-client-sync` | R, then E (approved fixes) | Drift audit of the client API layer against `Core.Api/Controllers` |
| `docs-sync` | E (Core.Client README/CLAUDE.md) | Updates the client docs after approval |
| `docs-api-sync` | E | Combined entry: `api-client-sync`, then `docs-sync` |
| `git-chunk-commits` | G (commits only) | Same as the root skill, with client scopes |
| `smart-rebase-to-stage` | G | Same as the root skill, with client conflict rules and verification |
| `tag-release-logs` | G | Pointer to the root release chain plus client specifics |

## Recommended run order for a full quality pass

Build first, report-only audits next, edits last, git at the very end. Audits do not change files; run them before any fixing so the findings describe one consistent state.

Backend, then client:

1. Backend build: `dotnet build BackendStarter.slnx` (R). Fix compile errors before anything else.
2. `arch-audit` (R), backend.
3. `quality-audit` Part B = `test-maintenance` (E, only after approval) when new behavior needs tests. Targeted `--filter` runs while working; the full `dotnet test BackendStarter.slnx` once, right before merging to `stage`.
4. `security-audit` (R), backend.
5. `db-ops` health check (R) if the change touches persistence or migrations.
6. `docs-api-sync` = `docs-sync` then `api-collection-sync` (E).
7. Client `build-ops` (R): `npx tsc --noEmit -p tsconfig.json`, `npm run build`, `npm run prettier`, `npm run lint`.
8. Client `arch-audit` (R).
9. Client `security-audit` (R).
10. Client `docs-api-sync` = `api-client-sync` then `docs-sync` (E, after approval).
11. Re-run the step 1 and step 7 builds if steps 3, 6 or 10 changed files.
12. `git-chunk-commits` (root; client-only changes can use the client one): commits only, explicit paths. Then, only when asked, `smart-rebase-to-stage` and `tag-release-logs`. Pushing always needs the owner's approval.

Notes: `quality-audit` and both `docs-api-sync` skills are shortcuts that run their parts in this order; calling a part directly is always fine. No skill deploys, and none pushes.
