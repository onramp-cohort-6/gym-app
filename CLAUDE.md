# CLAUDE.md

Project rules for Claude Code in **gym-app**, a gym community platform: one repository. The .NET API
and the React client are built and run together. The mobile app (`Core.Mobile/`, Flutter) is the third part and runs on its own.

## Layout

```
Core.Api/ Core.Application/ Core.Domain/ Core.Infrastructure/ Core.Test/   .NET backend (Clean Architecture)
Core.Client/                                                                React client (the UI layer)
Core.Mobile/                                                                Flutter member app
docs/backend/                                                               backend starter README and CLAUDE.md
```

- Runtime target: React at `/`, the API at `/api/v1`. One server in production, one `dotnet run` in development.
- Hosting code (static files, SPA fallback, dev proxy) goes in `Core.Api` only (`Core.Api/Spa/`). `Core.Domain`,
  `Core.Application` and `Core.Infrastructure` never know the client exists.
- The client talks to the API over HTTP only (`Core.Client/src/infrastructure/api/`).

## Guides (read before changing code in that area)

- Backend: docs/backend/CLAUDE.md (full guide: `docs/backend/README.md`)
- Client: Core.Client/CLAUDE.md
- Mobile: `Core.Mobile/CLAUDE.md`
- Where the code came from and how to take starter updates: `STARTERS.md`

Where a starter guide still says `backend/`, `frontend/` or "one repository with `git subtree`", the
paths in this file win: the backend is at the repository root and the client is `Core.Client/`.
Ports differ from the guides too: API https 7125 and http 5121 (guides: 7025, 5120), Vite 5273 (guide: 5173).

## Gym platform

Data model: `docs/gym/er-diagrams.md`. One gym = one workspace.
API contract: `docs/gym/api-contract.md` (conventions, routes per owner, SignalR events); generated: `/openapi/v1.json`.

- Every gym-owned table has its own `WorkspaceId`, including child tables. A child row has the
  same `WorkspaceId` as its parent.
- Global tables: `Levels`, `Badges`, `Permissions`.
- User-scoped tables: `Users`, `PushDevices`, `RefreshTokens`.
- Other cases follow the tenancy matrix: `Workspaces` (tenant root), `Roles` (null `WorkspaceId` =
  global), `RolePermissions` (through `Roles`), `FeatureSwitches` (polymorphic scope),
  `OutboxEvents` (nullable, no FK).
- One global query filter on `WorkspaceId` applies to every entity that implements `IGymScoped` (`Core.Domain/Common`), using the session workspace set by `CallerContextService` (`ITenantScope`). Fail closed: no workspace means no rows. There is no silent platform-admin or job bypass: use `ITenantScope.Bypass("reason")` or `UseWorkspace(id)`. Starter tables that already carry a `WorkspaceId` are not auto-filtered; their handlers still filter explicitly. `TenancyArchitectureTests` fails a new table that is neither `IGymScoped` nor classified.
- Timestamps are UTC. Opening hours and schedule times are gym-local wall-clock times.
- Daily rules use the gym-local date, from `Workspace.TimeZone`. It is required for gyms (the column
  is still nullable, so gym code must enforce it).
- The gym logo is `Workspace.LogoUrl`. Do not add a second logo field.

## Rules

- Do not rename `Core.*` projects or namespaces. Keep changes to starter code small, so porting
  starter updates stays easy. Project settings (names, ports, JWT, workflows, Docker) go in their own commits.
- Gym feature slices are allowed, but only those in `docs/gym/er-diagrams.md`. No other domain features.
- Verify facts in the code. If a stated fact is wrong, stop and say so instead of working around it.
- Work in stages: show the plan, wait for approval, implement, verify, report, commit a checkpoint.
- Ask before every `git push`. Never deploy. Never push to the two source starter repositories
  (`dotnet-backend-starter`, `react-admin-starter`).
- Commits: Conventional Commits, explicit paths (never `git add -A` or `git add .`), no `--no-verify`.
  No AI attribution lines (no `Co-Authored-By`, no "Generated with").
- No secrets in the repository: no real keys, passwords or tokens, in code, config or history.
- Every new .NET test has `/// <summary>` XML docs.
- `dotnet test` and `dotnet ef` must never need or start npm.
- `.dockerignore`: never exclude `Core.Client/docs/` or `Core.Client/.claude/` (Tailwind scans them; the CSS changes). Re-check the CSS hash after any change (see README, Docker).

## Git workflow

Adds to the rules above, which all still apply: ask before every push, never push to the two source
starters, no AI attribution lines, explicit paths only. The backend and client guides say to push every
change before ending a session: asking first wins.

### Branches
- Every task uses its own short-lived branch from `development` and a draft PR into `development`.
  Delete the branch after the merge.
- Before creating a branch, look for an existing issue for the task: take the ticket ID from the task or
  the intended branch name (`S0.11`, `M3.10-B`) and search with
  `gh issue list --repo onramp-cohort-6/gym-app --state all --search "<id>"`.
  - One clear match: create the branch with
    `gh issue develop <N> --name <type>/<ticket-id>-<slug> --base development`, so the issue and the branch
    are linked, and put the ticket ID in the branch name.
  - Several or unclear matches: show them and ask which one. Never guess.
  - No match: follow "Ticket and assignee" under Pull requests.
  - Promotion branches and pure CI fixes need no issue: say "none needed" and branch as usual.
- Only `main`, `stage`, `development` are long-lived. No direct pushes to them.
- Feature PRs target `development`. Promotion: `development` -> `stage` -> `main`. The repository's
  default branch is still `main`, so set the base branch on every PR.
- Merge feature PRs with a merge commit, like promotion PRs. Never squash or rebase them: the branch
  history stays intact and a branch built on another needs no rebase after its parent merges.

### Promotion rules (no exceptions, hotfixes included)
- Feature branches go into `development` only.
- A PR into `stage` comes only from `development`; a PR into `main` comes only from `stage`.
- No direct pushes to `development`, `stage` or `main`. A hotfix also goes `development` -> `stage` -> `main`.
- `promotion-guard` fails a PR with the wrong head branch. It cannot block the merge: that needs branch
  rules set by a repository admin, so follow these rules even when GitHub allows otherwise.

### What CI runs
- PR into `development`: size check, backend build, and client lint, type check and generated-API-types check (only for the parts changed). No tests.
- PR into `stage` and push to `stage`: full CI. The push publishes the images, tagged `tree-<git tree hash>`.
  When everything passed, mobile included, the commit and both images get the next `vX.Y.Z-rc.N` tag
  (`.github/scripts/release-version.sh`). The deploy job is skipped while a `STAGING_*` secret is missing.
- Push to `main`: retags the images of the same tree. The full CI runs there only if they are missing. Then
  it tags `vX.Y.Z` (from the rc tag with the same files) and publishes a GitHub Release with a changelog.
- Nothing runs on push to `development`.
- Mobile (`mobile.yml`, Flutter): path filtered, it runs only when `Core.Mobile/**` or the workflow file
  changes, and the backend and client checks do not list `Core.Mobile`, so a mobile-only change starts
  nothing else. PR into `development`: format check and analysis only. PR into `stage`: also the tests, an
  unsigned release build and the OpenAPI export. On push to `stage`, `ci.yml` calls it whatever changed. It
  uses the Flutter version pinned in `Core.Mobile/.fvmrc`.
- Security scanning (new): Dependabot opens monthly grouped update PRs into `development`; CodeQL
  (`codeql.yml`) runs on PRs into `stage` and weekly, never on push to `development`; the image build in
  `ci-docker.yml` runs Trivy on both images before they are published and fails on fixable HIGH and CRITICAL
  vulnerabilities; `security.yml` adds a weekly Trivy scan of the repository files. Accepted findings go in
  `.trivyignore` with a reason and an expiry date. Third-party actions are pinned to a commit SHA with the
  version in a comment. None of these checks is required for merging (README, "Security scanning").

### Commits (Conventional Commits 1.0.0)
- `<type>(<scope>)!: <short description>`; scope and `!` are optional.
- Scope = a ticket number or the part of the code: `feat(orders): add order cancellation endpoint`.
- `feat` = minor bump; `fix`, `perf` = patch; `docs`, `refactor` = no bump.
- Also allowed, no bump: `chore`, `ci`, `test`, `build`, `style`.
- Not user-facing = no bump. `!` or a `BREAKING CHANGE:` footer = major.
- The PR title follows the same format.

### Pull requests
- One concern per PR. If it mixes concerns, split it and ship the urgent, low-risk part first.
- Size (changed lines):
  - under 100: one code owner approval;
  - 100 to 400: one approval from another team member;
  - over 400: the size check warns; the description says why the PR cannot be split;
  - over 1,000: the size check fails. Only an explicit, agreed exception (label `size-exception`),
    for example early in the project.
- Lifecycle: open as Draft -> automated checks (lint, type check, unit tests) -> size check -> code
  owners requested as reviewers -> review -> approval and merge.
- Fill in every section of the PR template.
- While `main` is the default branch GitHub does not close an issue at a merge into `development`, so
  `.github/workflows/close-linked-issues.yml` closes it (once that file is on `development`).
- UI or behaviour change: attach visual proof (screenshots, a recording or logs).
- Review comments start with `blocking:`, `suggestion:`, `nitpick:` or `question:`.

Ticket and assignee (every PR):
- Ticket first, then the branch, then the PR. Never open a PR without a ticket, and never leave one
  unassigned.
- Assign the PR to the person who opens it: `gh pr create --assignee @me`. Never assign it to someone
  else. Reviewers are set separately.
- Search open and closed issues before creating a ticket. Never create a duplicate. If several match, ask.
- No ticket exists: create one in the same style as the others (title with the next free ID, acceptance
  criteria, owner, sprint, layer and priority labels). Assign it to the person doing the work, add it to
  project 2 and fill Status, Owner, Sprint, Start date and Target date.
- Link the ticket with `Closes #N` in the PR body. It closes when the PR is merged into `development`.
- The PR finishes only part of a ticket: do not link the big ticket. Create a smaller ticket for this part,
  use `Closes #<small>`, and add `Part of #<big>` as text.
- Exception: promotion PRs and pure CI fixes need no ticket, but still need an assignee.
- After opening the PR, check that the assignee and the linked issue are set, and show both.

## Serving the client (published app)

`dotnet publish Core.Api` builds `Core.Client` and puts it in `wwwroot`. `Core.Api/Spa/SpaHosting.cs` then serves it:
static files with `wwwroot/uploads` hidden (the client static files never expose uploads; the storage provider's own `.webp`-only mapping does), and an `index.html` fallback
for client routes only (GET/HEAD; never under `/api`, `/health`, `/openapi`, `/swagger`, `/uploads`, `/assets`, and
never for a path that looks like a file). Hashed `/assets/*` are immutable for a year, `index.html` is `no-cache`.
`SecurityHeadersMiddleware` keeps `default-src 'none'` for server paths and gives client responses the headers of
`Core.Client/nginx/security-headers.inc`; change one, change the other (`ClientHostingTests` compares them).
The local file storage provider serves its uploads through its own mapping (`Core.Api/Spa/LocalUploadsHosting.cs`): only `FileStorage:Local:BasePath`, at `FileStorage:Local:BaseUrl`, `.webp` files with flat generated names, no listing, only while the provider is `Local`. That mapping is separate from the client static files, so `wwwroot/uploads` stays hidden from them. Both storage providers delete only URLs under their own base.

## Commands

```bash
# .NET 11 SDK and dotnet-ef 11 are expected on PATH (Linux: export DOTNET_ROOT=$HOME/.dotnet).
dotnet build BackendStarter.slnx
dotnet test BackendStarter.slnx          # needs Docker (Testcontainers)
cd Core.Client && npm ci && npm run lint && npm run build

# Development: API + Vite with hot reload in one command (needs the database up; see run-starter.sh)
dotnet run --project Core.Api --launch-profile https
# Same, with the team's dev secrets from Infisical (README, "Secrets from Infisical"); never print their values
infisical run --env=dev -- dotnet run --project Core.Api --launch-profile https
```

## Starter updates

The starters are the source of truth and nothing links this repository to them in git. To take an
update, ask Claude to compare the starter's `stage` branch with the commit recorded in `STARTERS.md`,
port the relevant changes by hand, build and test, then update the recorded commit. To send a fix back,
make one isolated `fix(starter):` commit without project code, and open a pull request in the starter;
never push to its `stage`, `main` or `development` directly.

## Docs travel with the change
Every change updates its matching docs in the same PR. The PR body lists what was updated, or says "no doc change" and why.
- Route, request, response or permission: docs/gym/api-contract.md, bruno/, postman/collection.json, Core.Client/openapi/v1.json and Core.Mobile/openapi/v1.json with their generated clients, docs/backend/CLAUDE.md (endpoint table and feature section).
- Error code: docs/gym/error-codes.md (and app_en.arb, app_ar.arb if a member sees it).
- SignalR event: "SignalR events" in the contract.
- Table or column: docs/gym/er-diagrams.md and docs/er-diagram.md.
- Config key, job, command or rule: that layer's CLAUDE.md and README.
Fix any stale line you find in a doc you are editing.
