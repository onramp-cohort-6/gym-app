# Session Handoff — starter (architect)

> **Any new architect session: read this whole file first.** Then pull both repos and read
> `ARCHITECT.md`. This file is identical in both repos (`starter-workspace/`); keep it that way.

---

## Where we stopped (2026-11-02, after two autonomous passes)

- **Phase 19 is complete.** The Tenant→Workspace migration is merged in both repos: Stage A
  (01–05, 07, 11), Stage B (06), Stage C rename (08 backend + 09 frontend) and step 10 (backend
  c62505b: `/api/v1/tenants` aliases and the `tenant_id` claim removed, dead
  `Users.WorkspaceRequired` branch removed, `TenantScopingTests` → `WorkspaceScopingTests`, docs
  incl. Cloudflare R2 storage, Plan.md Phase 19 ✅).
- **Phase 9 (staging) is code-ready, waiting on the server** (backend e1aa45e): `deploy/staging/`
  (Postgres → migrator → API → Caddy TLS), Dockerfile `migrator` target, deploy workflow (off until
  `STAGING_DEPLOY_ENABLED`), runbook, `docs/frontend-integration.md`; the first platform admin is
  seeded only from `Seed:*` config outside Development; forwarded headers; OpenAPI on staging.
- **Bug fixed** (backend a4de1d4): the SignalR notification hub now lives at
  `/api/v1/hubs/notifications` — the frontend's path; before, real-time notifications never
  connected (negotiate 404). Frontend cleanup merged (182bb29). Backend `stage` 466/466 tests.
- Both passes were implemented by the architect directly, on the owner's instruction to take over
  end-to-end; their log is the root `PROGRESS.md` in both repos.
- Everything is on `origin/stage` in both repos: code, workspace docs, prompts, skills. Nothing is
  left only on the first machine except worktrees whose branches are all pushed.
- First thing: bring the dev DB on the machine you use up to date (Next actions 1), then set up
  the staging server (Next actions 2).

---

## Resume on another device

The paths in this file are the first machine's (`D:\Work\Projects\starter\...`). On another
machine, use the same layout under any root and read the paths below relative to it.

```bash
# 1. Repos (skip if already cloned; otherwise just `git fetch` and `git switch stage && git pull`)
git clone https://github.com/yasserbraidy/dotnet-backend-starter
git clone https://github.com/yasserbraidy/react-admin-starter
git -C dotnet-backend-starter switch stage
git -C react-admin-starter switch stage

# 2. Architect worktrees (absolute paths — see "Rules that bite")
git -C dotnet-backend-starter worktree add --detach "$PWD/.architect/backend" origin/stage
git -C react-admin-starter worktree add --detach "$PWD/.architect/frontend" origin/stage
```

- Start the architect session with `.architect` as the working folder, and tell it to read
  `.architect/backend/starter-workspace/SESSION_HANDOFF.md` and `ARCHITECT.md`.
- **Local dev DB is per machine.** The `starter-db` there may be at any migration. Before
  running the backend from `stage`, the owner runs, from the main backend checkout on `stage`:
  `dotnet ef migrations list --project Core.Infrastructure --startup-project Core.Api` and, if
  anything is pending, `dotnet ef database update` with the same flags. (Architect never runs it.)
- Backend tests need Docker running (Testcontainers).
- The skills (`.claude/skills/`) now come with the repos; nothing to copy by hand.
- Owner preferences that apply everywhere are in "Rules that bite" and "Decisions already made"
  (no AI attribution; architect hands back prompts, never fixes code itself).

---

## Your role

Lead architect for the two starter repos. You plan, write prompts for implementation agents, and
review what they push. You do **not** write feature code, run migrations, merge, deploy, tag or
touch a database unless the owner explicitly says so for that action. The owner runs the agents in
separate sessions, pastes your prompt wrappers into them, and brings their reports back. Full
role, rules, checklist and templates: [`ARCHITECT.md`](ARCHITECT.md).

---

## Where everything is

| What | Where |
|---|---|
| Backend repo | `D:\Work\Projects\starter\dotnet-backend-starter` — github.com/yasserbraidy/dotnet-backend-starter |
| Frontend repo | `D:\Work\Projects\starter\react-admin-starter` — github.com/yasserbraidy/react-admin-starter |
| Shared branch | `stage` (both repos). `main` = production-ready releases only. |
| This workspace | `starter-workspace/` at the root of BOTH repos (identical copies, prompts excepted) |
| Architect's own checkouts | `D:\Work\Projects\starter\.architect\backend` and `\frontend` — git worktrees, detached at `origin/stage`; push with `git push origin HEAD:stage`. Never use the owner's main checkouts: agents work there. |
| Active plan | [`docs/workspace-migration.md`](docs/workspace-migration.md) (numbered §, cited by prompts) |
| Full design spec | backend `docs/superpowers/specs/2026-10-25-workspace-migration-design.md` |
| Master roadmap | backend `Plan.md` (Phase 19 "Finishing pass", "Recommended order") |
| Overview for humans | backend `docs/workspace-migration-guide.html` (ERDs before/after) |
| Run order | [`agent-prompts/2026-11/00-README.md`](agent-prompts/2026-11/00-README.md) |
| Repo rules | backend `CLAUDE.md`, frontend `CLAUDE.md`; skills in each repo's `.claude/skills/` |

---

## Status

✅ done · ⏳ in progress / waiting · ⬜ not started · ⏸ blocked / parked

| Step | Prompt | Branch | State |
|---|---|---|---|
| 01 | Backend: fix 2 failing account tests | `fix/failing-account-tests` | ✅ merged to stage 2026-11-01 |
| 02 | Backend: Stage A batches A1+A2 (platform admin flag, session workspace, caller context from membership) | `ws/stage-a-1` | ✅ merged 2026-11-01 (+ architect fixes 9af1a5f) |
| 03 | Frontend: prep (platform_admin claim, no branch tree, workspace-scoped role picker) | `ws/fe-prep` | ✅ merged 2026-11-01 (+ architect fix b1ba6d4) |
| 04 | Backend: Stage A batches A3+A4+A5 | `ws/stage-a-2` | ✅ merged to stage 2026-11-01 (1dbb45c), 442/442 on merged stage |
| 04b | Backend: review fixes for 04 | `ws/stage-a-2` @ 19f7bf8 | ✅ approved 2026-11-01 (442/442, history rewritten without attribution) |
| 05 | Frontend: FE-2 internal Tenant→Workspace rename | `ws/fe-rename` @ f7738bb | ✅ approved with nits; merged to stage 2026-11-01 (f942cd6) |
| 06 | Backend: Stage B — remove tenant tree | `ws/stage-b` @ 7181304 | ✅ merged to stage 2026-11-01 (33854f7) on owner's OK; 440/440 on merged code. `starter-db` already had the migration |
| 06b | Backend: finish 06's verify (scratch round-trip, arch-audit, remove stray files) | none (no commits) | ✅ done 2026-11-01: round-trip clean on scratch `starter_06b` (dropped), arch-audit Rules 17–18 pass, stray files deleted |
| 07 | Frontend: screens for the new access rules | `ws/fe-stage-a` @ 7a0a907 | ✅ merged to frontend stage 2026-11-01 (eb60d6f) on owner's OK; merged code identical to the verified branch. Owner skipped the UI pass (agent's checks were API-level) |
| 07b | Frontend: review fixes for 07 | `ws/fe-stage-a` @ 7a0a907 | ✅ approved 2026-11-01 (tsc 0, build OK, eslint 0 new). Merged with 07. |
| 11 | Backend: user detail follows the list's visibility rule (Q3) | `ws/user-detail-visibility` @ 2b7d0a0 | ✅ merged to stage 2026-11-01 (f2a0a18), 448/448 on merged code. trial merge with `ws/stage-b` is conflict-free |
| 08 | Backend: Stage C rename (R1–R3) | `ws/stage-c-backend` @ d099b87 | ✅ merged to stage 2026-11-01 (0f2cc2d) together with 09, on owner's OK; 467/467 on merged code. Migration `RenameTenantToWorkspace` not yet applied to `starter-db` |
| 09 | Frontend: FE-4 switch to new contract | `ws/fe-contract` @ dbf59c8 | ✅ merged to frontend stage 2026-11-01 (34a3b11) together with 08; merged code identical to the verified branch |
| 10 | Backend: finish Phase 19 (drop old routes/claim, R6, docs) | `ws/finish` @ 2c6a585 | ✅ merged to stage 2026-11-02 (c62505b). Implemented by the architect on the owner's overnight "take over end-to-end" instruction; 466/466 on merged code; manual checks 1–5 passed on scratch `starter_10` (dropped). No migration |
| — | Skills from PMS + no-attribution rule | `stage` | ✅ committed and pushed 2026-11-01 (backend 36f5c36, frontend e6c9f86). The first machine's main checkouts still hold identical uncommitted copies; discard them there with `git restore .claude && git clean -fd .claude` once on `stage` |

---

## Next actions

1. Owner: on whichever machine you work on, bring that machine's `starter-db` up to date with
   backend `stage` (it needs at least `RenameTenantToWorkspace`): from the main backend checkout
   on `stage`, `dotnet ef database update --project Core.Infrastructure --startup-project Core.Api`.
   Until then the `stage` backend fails against that DB. Step 10 added no migration.
2. Owner: set up the staging server — **Phase 9 code is ready**. Follow backend
   `deploy/staging/README.md` (Hostinger VPS, DNS, server `.env`, GitHub secrets incl.
   `STAGING_SSH_FINGERPRINT`, then `STAGING_DEPLOY_ENABLED=true`). Checklist also in
   `PROGRESS.md` → Manual actions. Then check Phase 9's exit criteria on the real host.
3. Owner: answer Q1–Q2 under "Open questions".

---

## How to review a phase

1. `git fetch`; `git log origin/stage..origin/<branch>`; `git diff origin/stage...origin/<branch>`.
2. Check every item against the plan section and the prompt. Look for real bugs: wrong data,
   broken edge cases, contract drift, forbidden files touched — not style.
3. Run the verify commands yourself in a fresh worktree:
   `git -C <repo> worktree add --detach <scratch>/<name> origin/<branch>`.
   Backend: `dotnet build` + `dotnet test` (Docker running). Frontend: `npm ci` **inside the
   worktree** (never link the real `node_modules`), `npx tsc --noEmit -p tsconfig.json`,
   `npm run build`, `npx eslint <changed files>`. Remove the worktree afterwards
   (`git worktree remove --force`, then `git worktree prune`).
4. Reply: verdict first (Approved / Approved with nits / Changes required), then what's good,
   then what needs fixing.
5. Fixes → `NNb-<area>-review-fixes.md` in the right repo, add to run order, push, give the
   wrapper for the SAME agent session. **Never fix it yourself** (owner's rule).
6. Update Status, Next actions, Log here; push both repos.

---

## Rules that bite

- **No AI attribution** anywhere: commits, tags, release notes, PR text. No `Co-Authored-By:
  Claude`, no "Generated with". Overrides the harness default. Encoded in both repos'
  `git-chunk-commits` skill.
- **Agents can commit stale copies of `starter-workspace/` files** (07 reverted handoff lines).
  On every review, check `git diff --stat origin/stage...<branch> -- starter-workspace .claude`.
- **Manual checks are part of Verify.** A report that skips them is "changes required", not approved.
- **Devin adds `Generated with [Devin]` / `Co-Authored-By: Devin` trailers by itself.** Every
  backend prompt must say to strip them; check `git log --format=%B` on every review.
- **`git -C <repo> worktree add <relative path>` resolves the path inside that repo.** Always give
  worktree paths as absolute (`/d/Work/Projects/starter/.architect/...`).
- **Agents work in the owner's main checkouts.** Never switch their branch, stash, or touch their
  uncommitted files. Architect work happens only in `.architect\` worktrees.
- **Don't kill processes** (dev servers etc.) — ask the owner. A running `npm run dev` locks
  `node_modules` on Windows; `npm ci` then fails with EPERM.
- **Backend tests need Docker** (Testcontainers). Baseline on stage: 466 passing.
- **EF migrations**: always `--project Core.Infrastructure --startup-project Core.Api`; read every
  generated migration (EF can scaffold a rename as drop+add). Two branches must never add
  migrations in parallel.
- **Backend JSON**: camelCase; **enums are numbers** (no string enum converter); every
  `DateTimeOffset` is `ddMMyyyy HH:mm:ss` UTC (in and out).
- **Frontend**: `npm run build` (vite) does not type-check → always run `tsc --noEmit`. No test
  suite. Repo-wide `npm run lint` and `prettier` fail on `stage` (pre-existing, incl. `_source/`)
  → compare changed files only. Never modify `src/core/` or `src/kit/`.
- **Wire names**: the wire uses `/workspaces`, `workspaceId`, `workspace_id` only. `/api/v1/tenants/*` and the `tenant_id` claim were removed in
  step 10; no `tenant` left in frontend `src` or in backend code outside migration history and tests that check the old names are gone.
- **Review → prompts, not fixes.** Hand back `NNb` prompts; the owner runs them.

---

## Decisions already made

| Date | Decision | Where |
|---|---|---|
| 2026-10-25 | Flat Notion-style workspaces; identity vs membership; platform admin = `User.IsPlatformAdmin`; session workspace on the refresh token; scoping through memberships; drop tenant tree; rename in batches | spec Decisions 1–4 |
| 2026-11-01 | `RefreshToken.CurrentWorkspaceId` / `User.LastWorkspaceId` nullable, ON DELETE SET NULL | spec §Data migration 3 |
| 2026-11-01 | Migration lands before staging/production (Plan.md "Recommended order") | Plan.md |
| 2026-11-01 | Workspace admins can create custom roles in their workspace; platform admin sees inside all workspaces; last Admin deactivated → workspace suspended (defaults, applied in step 04) | plan §6 (confirm: Q1) |
| 2026-11-01 | Wave 2 contract: UserResponse keeps `tenantId/roleId/roleLevel` (from membership) + `isPlatformAdmin`, `workspaceCount`; `GET /tenants` = member workspaces for non-platform; `PUT /users` role change only on an existing membership; notifications limited to current workspace; identity writes platform-admin only | plan §4 |
| 2026-11-01 | Architect reviews hand back fix prompts; never edits code | owner |
| 2026-11-01 | No AI attribution in commits/tags/release notes/PRs | owner |
| 2026-11-01 | Workspace docs live on `stage` in both repos; every docs change is committed and pushed to both straight away | owner |
| 2026-11-01 | Q3: `GET /users/{id}` applies the same level rule as the users list (co-members at or above your level in the shared workspace → 403 `Users.OutOfScope`; self and platform admins unaffected) — step 11 | owner |

---

## Open questions for the owner

- **Q1:** Confirm the three defaults applied in step 04 (custom roles per workspace; platform admin
  sees inside every workspace; last Admin deactivated → workspace suspended).
- **Q2:** Frontend CI runs repo-wide `npm run lint`, which fails on `stage` today. Add a small
  housekeeping prompt (exclude `_source/`, fix or baseline the rest) after step 05?

---

## Log

- 2026-11-02 — Second autonomous pass (owner: "continue"): frontend dead-mapping cleanup (182bb29); Phase 9 code-side on `ws/staging-prep` merged as e1aa45e (staging compose + Caddy + migrator + gated deploy workflow + runbook + integration doc; security: no default admin password outside Development; forwarded headers; OpenAPI on staging; SSH host key pinned after an automated security review), smoke-tested locally over HTTPS; found and fixed the notification hub path bug (a4de1d4). All tests 466/466.
- 2026-11-02 — Overnight run (owner: "take over end-to-end"): implemented step 10 on `ws/finish` (ff3908f, 4254f7b, e85e08f, 76fd8ac, 2c6a585), verified (466/466, EF no pending model changes, greps clean, manual checks 1–5 on scratch `starter_10`, dropped; `starter-db` untouched), merged into backend `stage` (c62505b). Phase 19 complete. Added root `PROGRESS.md` to both repos.
- 2026-11-01 — End of day: committed the PMS-derived skills to `stage` (backend 36f5c36, frontend e6c9f86); added "Where we stopped" and "Resume on another device" to this file so work can continue on a second machine. Only step 10 remains.
- 2026-11-01 — Wrote 10 (`10-backend-finish-phase-19.md`): remove `/api/v1/tenants` aliases (move the two body records first) and the `tenant_id` claim; architect decision: delete the unreachable `Users.WorkspaceRequired` branch, the validator stays the single gate (422 `Validation.Failed`); rename `TenantScopingTests` and remaining test names; docs-sync incl. Cloudflare (not Cloudinary) file storage and the split CLAUDE.md endpoint table; Plan.md Phase 19 ✅. No migration.
- 2026-11-01 — Merged 08 (backend 0f2cc2d) and 09 (frontend 34a3b11) together on owner's OK. No conflicts (both stages had only workspace-doc commits since the branches); merged code identical to the verified branches; backend 467/467 on the merged code. Stage C rename done; `starter-db` still needs `RenameTenantToWorkspace`.
- 2026-11-01 — Reviewed 09 (`ws/fe-contract` dbf59c8): approved. Only wire names changed in the API layer, endpoint config, claim reads and one error map (plus one comment in `UserCreateForm.tsx`, accepted); translation code removed. Clean worktree: tsc 0, build OK, eslint 0 errors / 1 warning (same as stage), `git grep -i tenant -- src` and `/tenants` in the built JS both empty; no attribution, no forbidden paths. Manual checks 1–7 at API level through the Vite proxy against `ws/stage-c-backend` on scratch `starter_09` (dropped): every request on `/workspaces`, `workspaceId` filters work, renamed entity type shows. Both stages gained only workspace-doc commits since the branches were cut, so 08 and 09 merge cleanly.
- 2026-11-01 — Wrote 09 (`09-frontend-contract-switch.md`, frontend repo) from 08's shipped contract: ~30 lines in 11 files (API layer, endpoint config, claim reads, one error map); `/workspaces` routes, `workspaceId` query/bodies/rows, `targeting.workspaceIds`, renamed error code, `workspace_id` claim only; target `git grep -i tenant -- src` empty; manual checks against `ws/stage-c-backend` on scratch DB `starter_09`.
- 2026-11-01 — Reviewed 08 (`ws/stage-c-backend` d099b87): approved. Migration is renames only (FK/PK drop+add for names, delete behaviours identical to stage, `Down` exact reverse); scratch data check by agent kept probe rows both ways; EF reports no pending model changes; 467/467 in a clean worktree; no attribution; no forbidden paths; tenant grep leaves only the `/tenants` alias controller and the `tenant_id` claim; a normalised diff scan found no code line beyond the rename. Contract matches the prompt exactly. Held for 09 (they merge together).
- 2026-11-01 — Wrote 08 (`08-backend-stage-c-rename.md`): R1–R3 in the agent's own worktree; one rename-only migration `RenameTenantToWorkspace` (plus activity `EntityType` 'Tenant'→'Workspace'); `/api/v1/tenants/*` kept as hidden aliases of exactly today's routes (no class-level alias, so `POST /tenants` stays gone); no alias for JSON/query names (08 and 09 merge together); five error codes renamed; never applied to `starter-db` before merge; test class renames left for step 10.
- 2026-11-01 — Merged 06 (`ws/stage-b` 7181304) into backend `stage` on owner's OK (33854f7). No conflicts (CLAUDE.md auto-merged with step 11's change); tree greps clean; 440/440 on the merged code. Stage B done.
- 2026-11-01 — Reviewed 06b report (new session, no commits): migration round-trip Up→Down→Up on scratch `starter_06b` with psql checks after each, DB dropped; arch-audit Rules 17–18 pass (one note: `TenantRepository.GetAllAsync` unbounded, same as before, platform-admin only — accepted); four stray migration files deleted from the main checkout (confirmed: status clean). Step 06 approved, waiting for owner's OK to merge.
- 2026-11-01 — Merged 07 (`ws/fe-stage-a` 7a0a907) into frontend `stage` on owner's OK (eb60d6f), without the suggested UI pass; merged code identical to the verified branch (stage had only workspace-doc commits since the branch base).
- 2026-11-01 — Reviewed 07b (`ws/fe-stage-a` 7a0a907): approved. Handoff file restored (merge-base diff on `starter-workspace`/`.claude` empty); edit form seeds the role from the selected membership and compares against it; revoked-toast de-dup key clears after 5 s. Clean worktree: tsc 0, build OK, eslint 0 errors / 4 warnings (same as stage); no attribution. Manual checks 1–4 done at API level through the Vite proxy on scratch DB `starter_fe07b` (dropped), so the screens themselves weren't seen → owner UI pass before merge. Report says sole-admin demotion returned 400; the code maps `Workspace.SoleAdmin` to 409 and the frontend matches on the code, so no impact.
- 2026-11-01 — Reviewed 06 (`ws/stage-b` 7181304, report from a follow-up session that reconstructed the original run): code approved. All items match; greps clean; no attribution; 434/434 in a clean worktree; trial merge with stage (step 11) has no conflicts, 440/440; `Down` SQL scripted and correct. Not approved yet: the §5.1 pre-check output and the scratch round-trip weren't recorded, and arch-audit wasn't reported → 06b (verify only, also deletes the stray files). `starter-db` already has `RemoveTenantHierarchy` (5 flat workspaces); `ProbeDiff` never applied. Nit: `TenantRepository.GetAllAsync` loads whole rows where only ids are needed (small table, accepted).
- 2026-11-01 — Merged 11 (`ws/user-detail-visibility`) into backend `stage` on owner's OK (f2a0a18); merged code identical to the verified branch, 448/448.
- 2026-11-01 — Reviewed 07 (`ws/fe-stage-a` 1ab663f): changes required → 07b. Code is good (tsc 0, build OK, lint same 2 warnings as stage, clean access-revoked flow, correct notification mappers) but commit db5874e reverted handoff lines, manual checks were skipped, edit form clears the role on workspace change, and the revoked-toast de-dup key never resets.
- 2026-11-01 — Reviewed 11 (`ws/user-detail-visibility` 2b7d0a0): approved. Exact level rule, no new query, 448/448 in a clean worktree, no attribution. Noticed `ws/stage-b` (06) pushed at 7181304 from the agent's own worktree, plus untracked `RemoveTenantHierarchy`/`ProbeDiff` migration files left in the owner's main backend checkout.
- 2026-11-01 — Owner answered Q3: align user detail with the list. Wrote step 11 (`11-backend-user-detail-visibility.md`), to run after 06 merges and before 08.
- 2026-11-01 — Automated security review on stage: (1) "non-platform role change in `PUT /users`" — not exploitable, `UserScopeAuthorizer` returns `Users.PlatformAdminOnly` before the role block; (2) `GET /users/{id}` level-rule asymmetry with the list — real, low severity → Q3.
- 2026-11-01 — Merged 04 (`ws/stage-a-2` @ 19f7bf8) into backend `stage` on owner's OK (1dbb45c); 442/442 on the merged code. Wrote 06 (Stage B) and 07 (frontend screens from 04's shipped contract; no `isPlatformAdmin` toggle — not in the contract).
- 2026-11-01 — Reviewed 04b (`ws/stage-a-2` 19f7bf8): approved. All 5 items done as specified; 442/442 in a clean worktree; no attribution in history; Down round-trip verified by agent on a scratch DB. Step 04 ready to merge.
- 2026-11-01 — Merged 05 (`ws/fe-rename`) into frontend `stage` on owner's OK (f942cd6); merged code identical to the verified branch.
- 2026-11-01 — Reviewed 05 (`ws/fe-rename` f7738bb): approved with nits. tsc 0 errors, build OK, eslint on changed files 0 errors / same 8 warnings as stage. Nit accepted: sent-notifications list now unwraps the paged response (bug fix outside "no behaviour change").
- 2026-11-01 — Reviewed 04 (`ws/stage-a-2` e891f9f): 437/437 tests in a clean worktree, but changes required → 04b (user rows can expose a workspace the caller isn't in; `PUT /users` can demote a sole Admin; A5 migration `Down` can't run; role workspace mutable on update; Devin attribution on 2 commits).
- 2026-11-01 — Owner chose `stage` for workspace docs; workspace committed and pushed to both repos.
- 2026-11-01 — Architect workspace created (`starter-workspace/`), worktrees in `.architect\`. Agents for 04/05 still running.
- 2026-11-01 — Skills brought over from PMS (security-audit, smart-rebase-to-stage, tag-release-logs both; arch-audit, build-ops, api-client-sync frontend); backend arch-audit + test-maintenance updated; no-attribution rule added. Uncommitted.
- 2026-11-01 — Wave 2 prompts committed (ea7018b). Steps 04/05 handed to agents.
- 2026-11-01 — Wave 1 merged: 01, 02, 03. Backend 440/440 green on stage.
- 2026-11-01 — Review of wave 1: platform-admin-as-target hole, lossy migration Down, stale role responses — fixed by architect (before the "prompts, not fixes" rule).
- 2026-10-25 — Design spec + Plan.md reorder committed (b20dbb7); guide page b0e6897.

---

## Autonomous decisions log (2026-11-16 night)

Owner away overnight, full autonomy. Frontend S9/S10 screens, branch `feat/s9-s10-email-screens`. Backend contract: starter stage `9ff430e`.

- **Gate drives off the policy, not the token.** `GET /me/policy` now carries `mustVerifyEmail`; `ProtectedRoute` and the post-login layout send such a user to `/verify-email`. Why: the backend rule (`EmailVerificationRule`) is one place and the verify route and policy read are the only calls that stay open while gated, so the hint can never disagree with enforcement. No JWT claim was added.
- **A 403 `Auth.EmailVerificationRequired` revalidates the policy.** `throwMappedApiError` fires the browser event `app:email-verification-required`; `useMePolicy` listens and refetches. Why: the HTTP layer may not import UI, and a user can become gated mid-session (the platform admin flips the switch).
- **Order of gates:** credentials rotation, then forced password change, then email verification (the screen itself redirects to the earlier two first).
- **`/verify-email`, `/force-change-password` added to `PublicRoute` redirect exemptions.** Signed-in (but gated) visitors must be able to stay on these auth-chrome pages.
- **Forgot/reset password pages rewritten for the emailed-code flow** (`POST /auth/forgot-password`, `POST /auth/reset-password`). The old `forgotPassword`/`resetPassword` coming-soon flags and README row were removed. Endpoint paths were wrong (`/forgot-password`), now `/auth/...`. The neutral "if an account exists we sent a code" message is always shown (no enumeration). The identifier moves between the two screens through router state, never the URL.
- **The "Forgot password" link shows only when public `GET /settings` reports `passwordResetByEmail`;** the two pages show an info notice otherwise. New `useAppSettings` hook (SWR, public).
- **Sign-in gate switch on the Platform page** (`forceEmailVerificationAtSignIn`, off by default): a confirm dialog and a warning that the verify screen must be live and users informed. The PUT sends the current `requireEmailVerification` and `mfaFeatureEnabled` back unchanged (the backend command requires them).
- **New screens use English literals, not i18n keys.** Why: speed overnight and the other locales would otherwise ship machine text. Follow-up: move to `locales/lang/*` when the copy is final.
- **Support override (mark verified / change email) UI not built:** the starter has no per-user admin action surface for platform actions yet (the user detail page is read-only for this). The API function `apiSetUserEmailVerification` exists and is ready to wire. Follow-up.
- **No test suites run (owner rule);** `tsc --noEmit` and ESLint on touched folders pass. No push.

## Autonomous decisions log (2026-11-17)
- **Integrations: the detail section stays open after Save.** Saving no longer returns to the grid; the policy still refreshes (`me-policy`), so the test-email capability turns on in place. Why: (1) the owner wants the test form to appear right after saving without going back and re-opening; (2) "Back to Integrations" remains the only way out; (3) it applies to every integration so the behaviour is the same everywhere.
- **The Resend test panel shows as soon as a key is saved** (`hasSecret`, falling back to `secretMasked != null` on older backends) and is disabled, with a clear reason and a "Turn on" button, until the integration is on AND the `sendTestEmail` capability is true. Why: the capability flips a moment after the policy re-reads, and hiding the panel until then is exactly the "go back and re-open" problem.
- **Secret is never prefilled:** the saved key is shown only as the backend's masked preview (first 5 characters plus bullets) with a "Key is set" tag; the input stays empty with the placeholder "Enter a new key to replace it", and the PUT sends `secret` only when something was typed. After a successful save the box is cleared. Why: the owner asked to see it is set without being able to read it, and leaving it empty must keep the key.
- **Rate limits render from the schema keys** (`inviteCooldownMinutes`, `passwordResetCooldownMinutes`, `verificationCooldownSeconds`, `maxCodesPerHour`, `smsCooldownSeconds`, `whatsappCooldownSeconds`, `maxMessagesPerHour`, `pushCooldownSeconds`) in one "Limits" block with unit, help text and the backend default as the placeholder; digits only; empty = backend default. Why: (1) one generic renderer covers Resend, Twilio and Firebase with no per-integration code; (2) a key the backend does not list yet simply does not render, so the UI works against an older backend; (3) values are strings because the settings object only holds strings.
- **Templates are stored in the `templatesJson` setting** (a JSON array held in a string) and only shown when the schema declares that key. The published list comes from `GET /integrations/{id}/resend-templates`; any failure becomes a friendly note, because adding by alias still works with a sending-only key. Why: (1) the settings validator only accepts string values, so the list must be a string; (2) listing needs a full-access key, sending does not.
- **The test panel sends one of three things:** the plain message, the shared code template (`useCodeTemplate`, no subject), or a saved template by alias with optional subject and variables. The template list it offers is the in-form list (saved or not), because the backend only needs the alias.
- **API calls live in two small hooks next to the section** (`useResendTemplates`, `useSendTestEmail`) so the section components stay presentational; the types and the two API functions are in `IAccountSettings.ts` and `accountApi.ts`.
- **Not done:** `src/infrastructure/api/accountApi.ts` and `Integration/index.tsx` were already not Prettier-clean before this change and were left as they were to avoid a noisy diff. No tests run (owner rule); `tsc --noEmit`, ESLint and `vite build` are the checks.

## Autonomous decisions log (2026-11-17): invite or force add, workspace owner labels
- **Workspace pickers show the owner.** `workspaceLabel` ("Name — First Last (email)", "+N" for more admins) is used in the create-user form, the users filter and table, and the notification compose picker, because every Personal workspace has the same name. It reads the `admins` array `GET /workspaces` already returns, so no backend change. Membership-based lists (`workspaceName` from `/auth/my-workspaces`) carry no admins and stay as they were.
- **Choice step.** Single mode: add form only. Multi mode: callers with `users.force-add` (or platform admin) pick Invite by email or Add directly; everyone else goes straight to the invite form. "Change method" returns to the choice. The hook derives the method from the policy (`installationMode` is now exposed by `useMePolicy`, null until loaded, so nothing flashes) and the session authority.
- **Invite needs the email service.** The invite form and its choice card are disabled with a plain notice while the `inviteByEmail` capability is off; non force-add users are offered nothing else.
- **Page padding.** The create page now uses the same `Container` and `mb-4` title row as Roles and the Users list, instead of `px-4 pt-4` plus a padded form; card inner spacing went from 4 to 5 (`gap-5`, `mb-5`) and the form columns from `gap-4` to `gap-6`.
- **Platform page refresh bug, root cause:** the Installation section kept a private copy of the policy (its own `apiGetMyPolicy` call in the component) and only patched that copy locally after a call; the shared `me-policy` and public settings caches were never revalidated, and the policy cache only revalidates on window focus, so other screens (and the sections themselves in some flows) kept the old state until a reload. The MFA flow refetched its own list but never refreshed the shared policy, and its refetch flipped the whole list into a loading state. Fix: installation state moved into a hook (`useInstallation`) that refetches from the server after every action; one `usePlatformRefresh` hook revalidates both shared caches (`me-policy`, `app-settings-public`) and is called after every MFA switch, sign-up pause, mode switch and gate change; the MFA refetch is silent (rows stay, skeletons only on the first load); controls are disabled with a loading state while a call runs; pause and resume now show a success toast.
- **Platform page layout:** a page header with a description, one `PlatformCard` per section (icon, title, one-line explanation, status badge), a two-column grid from the `xl` breakpoint (Installation, MFA channels and the sign-in gate on the left; support session, support users and allowed domains on the right), and a red-bordered Danger zone card at the bottom holding the irreversible Single to Multi switch (moved out of the Installation card) and sign-out-everyone, each behind a password dialog. Section components lost their own headers because the card draws them.
- **New wording uses `t(key, { defaultValue })`:** the new page description, badges and Danger zone strings fall back to English in the other locales until translated; the sign-in gate card keeps its existing English literals, as before.
