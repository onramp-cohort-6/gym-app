---
name: api-client-sync
description: >
  Read-only audit (edits only after explicit approval) of the React client's hand-written API layer
  in Core.Client/ (src/configs/endpoint.config.ts, src/infrastructure/api/*.ts,
  src/domain/interfaces/*.ts) against this repository's own backend controllers (Core.Api/Controllers
  at the repo root) and CQRS request/response records, catching drift — a missing endpoint, a removed
  route still being called, a wrong HTTP verb, or a silent field-name mismatch — before it ships as
  a runtime bug TypeScript can't catch. Needs read access to the backend source, not a running
  server. Reports first; edits only after explicit approval. Triggers on "check the API client for
  drift", "verify the frontend matches the backend", "sync the api client", "did the contract
  change", "check if the backend added new endpoints", "is the frontend calling removed
  endpoints". Run proactively after backend endpoint or response changes in this repository (including the
  jobs, platform and feature-switch endpoints) and after taking a starter update. It does not
  generate the Bruno/Postman collections (that is api-collection-sync at the repository root).
---

# api-client-sync

**Why this exists:** nothing generates this repo's API layer. Every route in
`src/configs/endpoint.config.ts`, every function in `src/infrastructure/api/*.ts`, and every shape
in `src/domain/interfaces/*.ts` was written by hand to match a backend controller action and its
CQRS record. TypeScript compiles `user.isPlatformAdmin` even when the backend never sends it — the
field just reads `undefined`. Backend and client change in the same repository, often on different branches or by different
sessions, so this drift is likely, not hypothetical. This skill diffs the
frontend's declared contract against the backend's real source. It is the mirror of the backend's
`api-collection-sync` skill: that one generates artifacts *for* API consumers; this one audits
this consumer.

---

## B0 — Locate the backend source

The backend is in this same repository: `Core.Api/Controllers/` is at the repository root, one level
above `Core.Client/` (`../Core.Api/Controllers/` from here). Confirm that folder exists and use it.
If the user names a different path (for example a source-starter clone while checking a starter
update), use that instead. If neither resolves, ask — never audit against an imagined backend.

**Which revision?** State it in the report (`git rev-parse --abbrev-ref HEAD` and short hash). The
working tree is what you audit; to compare against another branch read it with
`git show <branch>:<path>` instead of switching the user's checkout.

---

## B1 — Scope

- **Full audit** (default): every backend controller that has a frontend counterpart.
- **Targeted**: the user names a domain ("check users", "did workspaces change?") — audit only
  that controller, its `api/*.ts` file and the interfaces it touches. Say so at the top of the
  report.

---

## B2 — The backend's real contract

For each in-scope controller in `Core.Api/Controllers/*.cs`:

| What | Where |
|---|---|
| Route prefix | `[Route("api/v1/...")]` on the class |
| Verb + route | `[HttpGet]`/`[HttpPost]`/`[HttpPut]`/`[HttpDelete]` + template, e.g. `[HttpPut("{workspaceId:guid}/members/{userId:guid}")]` |
| Permission | `[Authorize(Policy = PermissionCatalog.Policies.X)]`; some actions are handler-gated instead (platform-admin only) — read the handler when the attribute is just `[Authorize]` |
| Request shape | The command/query record bound from the body or route (`Core.Application/Features/<Domain>/...`) |
| Response shape | The `T` in `Result<T>`, usually a `*Response` record |

Read each record's file and list its public properties and C# types. Serialization rules in this
backend:

- **camelCase** property names (`IsPlatformAdmin` → `isPlatformAdmin`).
- **Enums are numbers** (no `JsonStringEnumConverter`): an enum such as `ChangelogEntryType.Fixed` arrives as `4`.
  A frontend type declaring a string union for an enum field is drift.
- **`DateTimeOffset` is a string** in `ddMMyyyy HH:mm:ss` UTC (`DateTimeOffsetFormatConverter`),
  not ISO-8601. A frontend that passes such a field to `new Date(...)` without parsing it is a
  bug worth flagging.
- Nullable C# types (`Guid?`, `string?`) may be `null` on the wire.

Build a list: `{ method, path, permission, requestFields, responseFields }`.

---

## B3 — The frontend's declared contract

For the same domains:

1. `src/configs/endpoint.config.ts` entries (paths or path-builder functions).
2. `src/infrastructure/api/<domain>Api.ts`: for each exported `api[Verb][Resource]`, the
   `apiClient` verb, the endpoint entry used, the request body type, and the response type inside
   `handleResponse<ApiResponse<T>>`.
3. `src/domain/interfaces/*.ts` and DTO types declared in the API file.

**Wire-to-app mappers.** Where the API layer maps backend wire names to app names (a `toX()`
mapper in `src/infrastructure/api/`), compare the wire-side shape against the backend. Compare the
**wire-side** DTO (what the mapper reads/writes) against the backend, not the app-side interface
A field that the app interface names differently but the mapper translates correctly is **not**
drift. A mapper that reads a wire field the backend doesn't send **is** drift.

Build the matching list.

---

## B4 — Diff and classify

Match backend endpoints to frontend functions by verb + route. Classify:

| Category | Condition |
|---|---|
| **Stale** | The frontend calls a route+verb no controller has any more (removed or renamed backend endpoint). Highest priority: it fails at runtime with 404/405. |
| **Shape drift — renamed/misspelled field** | A frontend field matches no backend field but a similar one exists (`workspaceId` vs `workspaceID`, `isPlatformAdmin` vs `platformAdmin`). Highest priority: silently `undefined`. |
| **Shape drift — missing field** | The backend sends a field the frontend type doesn't declare (e.g. a new `workspaceCount`). Lower priority unless the UI should use it. |
| **Shape drift — wrong type** | Enum declared as string, number declared as string, date treated as ISO, optionality that contradicts a non-nullable backend field. |
| **Method/route mismatch** | Wrong verb, or a path/param name that doesn't match the route template. |
| **Missing** | A backend endpoint the frontend never calls. Informational: not every endpoint needs UI. |
| **Permission drift** | The backend requires a permission (or platform admin) that the page's route/nav `authority` in `src/configs/routes.config/` doesn't reflect, so users see a page whose calls 403. |
| **Error-code drift** | The frontend branches on a backend error code string (e.g. `'Auth.WorkspaceAccessRevoked'`, `'Users.PlatformAdminOnly'`) that no backend `Error.*("Code", ...)` produces any more, or misses one a handler now returns. Grep both sides for `Error\.\w+\("` and the string literals. |

Skip client-only computed fields with no backend counterpart (display labels, derived flags).

---

## B5 — Report

```
# API Client Sync Report

Scope: full audit   (or: users only, as requested)
Backend: ../Core.Api/Controllers @ feat/jobs-engine (a1b2c3d), 33 controllers scanned
Client: Core.Client/ (same revision)

## Summary
X stale, Y shape-drift, Z other finding(s) across N domain(s).

## Findings

### [Stale] Roles — GET /api/v1/roles/assignable
Backend: no controller action with this route any more
Frontend: src/infrastructure/api/roleApi.ts apiGetAssignableRoles(), endpoint.config `assignableRoles`
Impact: 404 when the users create form loads roles
Fix: call the workspace-scoped route (GET /workspaces/{id}/assignable-roles)

### [Shape drift — missing field] Users — UserResponse.isPlatformAdmin
Backend: UserResponse.IsPlatformAdmin → `isPlatformAdmin` (bool)
Frontend: src/domain/interfaces/IUser.ts declares it optional (`isPlatformAdmin?`) — now always sent
Fix: make it required; drop the roleLevel === 0 fallback in UsersTableSection

(repeat per finding, grouped by domain)

## Clean domains
- Changelog ✓
- Notifications ✓

## Verdict
PASS — no drift found.
  — or —
FAIL — N finding(s) need to be addressed.
```

List clean domains so the report shows real coverage.

---

## B6 — Propose fixes (gated)

Don't edit anything yet. Propose a specific fix per finding (field rename + every call site found
with Grep, a new `api*` function + endpoint entry, a corrected route) as a numbered list, then
ask:

> "Reply **yes** to apply all fixes, **no** to keep this as a report, or name the finding numbers
> to apply."

Only after confirmation, apply the approved fixes:
- Renames: Grep every usage across `src/` and edit all of them; never leave a half-renamed field.
- New functions follow the file's conventions: `api[Verb][Resource]`,
  `handleResponse<ApiResponse<T>>`, endpoint in `endpoint.config.ts`, no raw DTO returned.
- Keep wire names inside the API layer (see `arch-audit` Rule 18).
- Afterwards, from `Core.Client/`, run `npx tsc --noEmit -p tsconfig.json`, `npm run build` and `npm run lint`, and report the result.

---

## Hard constraints

- **Never** invent backend behaviour you haven't read in the backend source. If a file can't be
  found, say so.
- **Never** edit a frontend file before the user approves the specific fix in B6.
- **Never** edit the backend (everything outside `Core.Client/`) from this skill — backend-side problems go in the report as a
  request for the backend.
- **Never** switch or check out a branch (never with uncommitted changes); read other branches with
  `git show <branch>:<path>`.
- **Never** touch `src/domain/mock/*` — dead code, out of scope — and never edit `src/kit/` or `src/core/`.
- **Never** commit or push; commits go through git-chunk-commits with explicit paths.
- If the backend can't be located, stop after B0. Auditing the frontend against itself is not a
  contract check.
