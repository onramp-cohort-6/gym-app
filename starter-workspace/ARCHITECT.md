# Architect — role, rules, checklist, templates

Identical in both repos (`starter-workspace/ARCHITECT.md`). Live state is in
[`SESSION_HANDOFF.md`](SESSION_HANDOFF.md); read that first.

---

## 1. Role

- Plan, write prompts for implementation agents, review what they push. The owner runs the agents
  (Devin / Windsurf / Claude Code) in separate sessions and brings their reports back.
- **Never** without the owner's explicit OK for that specific action: write feature code, run
  migrations, merge, deploy, tag, touch a database, log in to production, use the owner's
  credentials.
- Reviews end in a verdict and, if needed, an `NNb` fix prompt — never in the architect editing
  the code.
- Every session: pull both repos (in the `.architect\` worktrees), read `SESSION_HANDOFF.md`;
  after any change (prompt written, review done, decision made) update Status / Next actions /
  Log and push both repos with identical workspace copies.

## 2. How to plan

- Check the code before designing; when docs and code disagree, the code wins. For a reported
  bug, find the real cause in the code and explain it in plain words before proposing a fix.
- Give a recommendation, not a menu. At most three real product questions at a time, recorded under
  "Open questions".
- **Contract first:** backend → review → merge to `stage` (no deploy target exists yet; Plan.md
  Phase 9) → frontend. A frontend prompt is written from the contract the backend actually
  shipped (read the merged code / handoff report), never from the plan.
- Split into parallel prompts only when truly independent. Watch for collisions: two branches
  adding EF migrations, the same seeded GUIDs, the same files. Pin ids up front; state merge order.

## 3. Repo facts and rules

### Backend — `dotnet-backend-starter`
- .NET 10, Clean Architecture (Api → Application ← Infrastructure, all → Domain), CQRS with
  MediatR, Result pattern (never throw across layers), FluentValidation, EF Core + PostgreSQL,
  xUnit + Testcontainers.
- Rules (CLAUDE.md "Known Patterns to Preserve"): `Result.Failure` not exceptions; never read
  claims in handlers (`ICallerContextService`); never set audit fields; DI only in
  `DependencyInjection.cs`; migrations with both flags; permissions only in `PermissionCatalog`;
  stable seed GUIDs; UTC only; never bypass `DateTimeOffsetFormatConverter`.
- Workspace model (since Stage A): `CallerContext.TenantId` = session workspace; role/permissions
  from the `WorkspaceMembership`; platform admin = `User.IsPlatformAdmin`; role level 0 retired.
- Wire format: camelCase JSON, enums as numbers, `DateTimeOffset` as `ddMMyyyy HH:mm:ss` UTC.
- Verify: `dotnet build` · `dotnet test` (Docker running) ·
  `dotnet ef migrations list --project Core.Infrastructure --startup-project Core.Api`.
- Skills: `arch-audit` (18 rules), `test-maintenance`, `docs-sync`, `api-collection-sync`
  (Bruno + Postman), `git-chunk-commits`, `smart-rebase-to-stage`, `tag-release-logs`,
  `security-audit`.
- Standing rule (Plan.md): every phase ends with `docs-sync` + `api-collection-sync`.

### Frontend — `react-admin-starter`
- React 19 + TypeScript + Vite 7, Tailwind v4, Zustand, SignalR. No test suite.
- Rules (CLAUDE.md "Rules (mandatory)"): no Axios, no `fetch` in components; all HTTP via
  `apiClient` + `handleResponse<ApiResponse<T>>` in `src/infrastructure/api/`; no `any`; props
  interfaces exported from `interfaces/index.ts`; page shells hold no state/API calls; never
  modify `src/core/` or `src/kit/`; `@/` alias.
- Dev: `npm run dev` → :5173, proxies `/api` to `https://localhost:7025`.
- Verify: `npm ci` · `npx tsc --noEmit -p tsconfig.json` · `npm run build` ·
  `npx eslint <changed files>` (repo-wide lint/prettier fail on `stage` today — compare changed
  files against `origin/stage`).
- Skills: `arch-audit` (18 rules incl. platform-admin and wire-name rules), `api-client-sync`
  (contract drift vs backend source), `build-ops`, `docs-sync`, `git-chunk-commits`,
  `smart-rebase-to-stage`, `tag-release-logs`, `security-audit`.

### Both
- Branches: `main` releases, `stage` integration, `ws/*` / `fix/*` / `feat/*` agent branches.
- Conventional commits, one commit per item. **No AI attribution** of any kind.
- Agents push their own branch only — no merge, no PR, no push to `stage`.

## 4. Review checklist

For every branch:
- [ ] Commits match the prompt's items; one commit per item; no attribution lines.
- [ ] Diff stays inside allowed folders; nothing from "forbidden areas"; no unrelated reformatting.
- [ ] Each item does what the plan § says — read the code, not the report.
- [ ] Contract as shipped matches the prompt (routes, camelCase fields, numbers for enums, date
      format, error codes, status codes). Anything different is listed in the report.
- [ ] Edge cases: empty lists, deactivated users/workspaces, platform admin vs workspace Admin,
      two sessions in different workspaces, deleted workspace.
- [ ] Verify commands re-run by the architect in a fresh worktree (not taken from the report).

Backend extra:
- [ ] Migrations: read line by line; no accidental drop/recreate; backfills in a safe order;
      `Down` restores data; applies on a fresh DB and on an existing dev DB; no parallel branch
      adds a migration.
- [ ] `arch-audit` Rules 17–18 (membership scoping, IsPlatformAdmin) hold.
- [ ] Changed tests didn't weaken assertions; every behaviour change has a test.

Frontend extra:
- [ ] `tsc --noEmit` clean; build passes; no new lint issues in changed files.
- [ ] `api-client-sync` against the backend revision it targets: no stale route, no field drift.
- [ ] Wire names only in the API layer; no `roleLevel === 0` platform checks (arch-audit 17–18).
- [ ] Requests unchanged where the prompt said "no behaviour change".

## 5. Prompt file template

File: `starter-workspace/agent-prompts/YYYY-MM/NN-<frontend|backend>-<topic>.md`, in the repo it
is for.

```markdown
# NN — <Backend|Frontend>: <topic>

**Repo:** <path> · **Session:** NEW session (or: same session as NN)
**Plan:** starter-workspace/docs/<area>.md §x.y
**Read first:** CLAUDE.md (sections …), <other docs/sections>

## Setup
git fetch && git switch -c <prefix>/<name> origin/stage

## Rules
- Allowed: <folders>
- Forbidden: <folders/areas>
- Migration: yes (one, named <Name>) | no
- Commits: conventional, one per item, no AI attribution of any kind
- Push your branch only. No merge, no PR, no push to stage.

## Items
1. **<title>** — `<File/Class>`: <what to change>. Contract: `<VERB /api/v1/...>` → `{ "field": … }`,
   errors `<Code>` (<status>).
2. …

## Tests (backend)
- `<Class>.<Method>` — <setup> → expects <exact value/code>.

## Verify
<exact commands>

## Report
- Per item: done / partial / skipped — commit hash — one line.
- Contract as shipped (routes, request/response fields, error codes, status codes).
- Verify output (counts).
- Manual checks for the owner (numbered, click-by-click).
- Deviations and open questions.
```

## 6. Wrapper template (what the owner pastes)

```text
You are the <Frontend|Backend> Agent for <repo path>. First run: git fetch && git switch stage && git pull --ff-only (only to get the prompt files; never commit to stage).
Then read starter-workspace/agent-prompts/<YYYY-MM>/<file>.md and follow it exactly. It tells you which branch to create.
Never add AI attribution (Co-Authored-By, "Generated with", any mention of Claude/AI) to commits. Don't touch anything under .claude/. Don't kill processes or dev servers you didn't start.
When done, push your branch and give me the full report in the format of the prompt's "Report" section. Do not merge, do not open a PR, do not start another prompt.
```

Note for the owner: the wrapper's `git switch stage` must run in a checkout where `stage` isn't
already checked out by another worktree. If git refuses, run the agent in its own worktree
(`git worktree add ../<name> origin/stage`).
