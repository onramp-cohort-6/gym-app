---
name: quality-audit
description: The post-feature quality gate for the .NET backend (repo root, Core.*), as one entry point that runs two existing skills in order - Part A is arch-audit (read-only rule scan: Clean Architecture, CQRS, Result pattern, performance, workspace model, UTC, client isolation), Part B is test-maintenance (Core.Test audit, missing-coverage proposal, tests written only after approval). It holds no rules of its own, so it never contradicts them. Use when asked to "audit this feature", "review before merging", "did I break any rules and is it tested", "quality check", or after a backend feature lands. A request naming one part ("check Rule 11", "add more tests") should call that skill directly. Does not cover Core.Client (use the Core.Client arch-audit and build-ops skills).
---

# quality-audit

A thin combined entry. The rules and the workflows live in the two skills below; read and follow them, do not restate or re-implement them here.

| Part | Skill | Edits files? | Gate |
|---|---|---|---|
| A - architecture and performance rules | `arch-audit` (`.claude/skills/arch-audit/SKILL.md`) | No, read-only report | None |
| B - test coverage | `test-maintenance` (`.claude/skills/test-maintenance/SKILL.md`) | Only `Core.Test/`, and only after the user approves the proposal table | Mandatory approval before any test is written |

| Request | What to run |
|---|---|
| "audit this feature", "review before merging", "did I break any rules and is it tested" | A, then B |
| "audit the codebase", "check everything", "check for performance issues", "check Rule N" | A only (call `arch-audit`) |
| "add more tests", "expand coverage", "what is missing from X's tests" | B only (call `test-maintenance`) |

## Order and hand-off

1. Run Part A. Report its verdict (PASS/FAIL, violations by rule). Do not fix violations unless the user asks; if they do, fix only the files named in the report.
2. Run Part B for the same feature or area. A clean Part A says nothing about test coverage, and a full test suite says nothing about rule violations: report both separately.
3. Verify with a build, `dotnet build BackendStarter.slnx`. Do not run the full test suite here: root CLAUDE.md says it runs once, right before merging to `stage`. Targeted `dotnet test Core.Test --filter "FullyQualifiedName~<Class>"` runs for new tests are fine (they need Docker; they never need npm).
4. Do not commit. Commits go through `git-chunk-commits` (explicit paths, Conventional Commits, no AI attribution lines), and nothing is pushed without the owner's approval.

## Repo facts both parts rely on

- Backend guide: `docs/backend/CLAUDE.md` (authoritative); repository rules: root `CLAUDE.md`.
- Starter rules: no gym or other domain features, never rename `Core.*` projects or namespaces, keep changes to starter code small. Report debt, do not fix unrelated starter code under cover of an audit.
- `dotnet ef` always with both `--project Core.Infrastructure --startup-project Core.Api`.
- The React client has no test suite; its checks are `npm run lint` and `npm run build` (Core.Client `build-ops` skill).
