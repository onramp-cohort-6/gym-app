# Run order — 2026-11

Identical in both repos. Each prompt file lives in the repo it's for
(`starter-workspace/agent-prompts/2026-11/` of that repo). Steps on the same row group can run in
parallel; anything below waits for the rows above to be reviewed and merged into `stage`.

Steps 01–05 predate this workspace: their prompts live in the backend repo under
`docs/superpowers/plans/` and are linked rather than copied.

| Step | File | Agent | Notes |
|---|---|---|---|
| 01 | backend `docs/superpowers/plans/2026-11-01-workspace-wave-1-prompts.md` (W1-BE-1) | Backend | ✅ merged. Failing account tests. |
| 02 | same file (W1-BE-2) | Backend | ✅ merged. Stage A batches A1+A2. Parallel with 01, 03. |
| 03 | same file (W1-FE-1) | Frontend | ✅ merged. Frontend prep. Parallel with 01, 02. |
| 04 | backend `docs/superpowers/plans/2026-11-01-workspace-wave-2-prompts.md` (W2-BE) | Backend | ✅ merged (1dbb45c). Stage A batches A3+A4+A5. |
| 04b | backend `04b-backend-stage-a-2-review-fixes.md` | Backend (SAME session as 04) | ✅ approved (19f7bf8). |
| 05 | same file (W2-FE) | Frontend | ✅ merged (f942cd6). FE-2 internal rename. |
| 06 | backend `06-backend-stage-b-drop-tree.md` | Backend (NEW session) | ✅ merged (33854f7) after 06b. Added migration `RemoveTenantHierarchy`. |
| 06b | backend `06b-backend-stage-b-verify.md` | Backend (NEW session) | ✅ done: round-trip, arch-audit, stray files removed. No commits. |
| 07 | frontend `07-frontend-stage-a-screens.md` | Frontend (NEW session) | ✅ merged (eb60d6f) after 07b. Written from 04's shipped contract. |
| 07b | frontend `07b-frontend-stage-a-screens-review-fixes.md` | Frontend (SAME session as 07) | ✅ approved (7a0a907), merged with 07. |
| 11 | backend `11-backend-user-detail-visibility.md` | Backend (NEW session) | ✅ merged (f2a0a18). No migration. Owner decision Q3. |
| 08 | backend `08-backend-stage-c-rename.md` | Backend (NEW session) | ✅ merged (0f2cc2d) with 09. R1–R3, own worktree. Rename-only migration. |
| 09 | frontend `09-frontend-contract-switch.md` | Frontend (NEW session) | ✅ merged (34a3b11) with 08. |
| 10 | backend `10-backend-finish-phase-19.md` | Architect (owner's overnight instruction) | ✅ merged (c62505b). No migration. Drops old routes and `tenant_id` claim, docs. |

Migration ownership (one branch at a time): 04 (A4 orphan backfill, A5 drop columns) → 06 (drop
`ParentTenantId`, remove `tenants.manage`) → 08 (rename tables/columns). No other step adds a
migration.

`NNb-…-review-fixes.md` files are added under the step they fix and run in the SAME agent session.
