---
name: api-client-sync
description: >
  Audits this frontend's hand-written API client layer (src/configs/endpoint.config.ts,
  src/infrastructure/api/*.ts, src/domain/interfaces/*.ts) against the real dotnet-backend-starter
  controllers and CQRS request/response records, catching drift — a missing endpoint, a removed
  route still being called, a wrong HTTP verb, or a silent field-name mismatch — before it ships as
  a runtime bug TypeScript can't catch. Needs read access to the backend source, not a running
  server. Reports first; edits only after explicit approval. Triggers on "check the API client for
  drift", "verify the frontend matches the backend", "sync the api client", "did the contract
  change", "check if the backend added new endpoints", "is the frontend calling removed
  endpoints". Run proactively after pulling backend changes, and after every backend wave of the
  workspace migration lands on stage.
---

# api-client-sync

**Why this exists:** nothing generates this repo's API layer. Every route in
`src/configs/endpoint.config.ts`, every function in `src/infrastructure/api/*.ts`, and every shape
in `src/domain/interfaces/*.ts` was written by hand to match a backend controller action and its
CQRS record. TypeScript compiles `user.isPlatformAdmin` even when the backend never sends it — the
field just reads `undefined`. During the workspace migration the backend and frontend change in
parallel on separate branches, so this drift is likely, not hypothetical. This skill diffs the
frontend's declared contract against the backend's real source. It is the mirror of the backend's
`api-collection-sync` skill: that one generates artifacts *for* API consumers; this one audits
this consumer.

---

## B0 — Locate the backend repo

Resolve, in order:

1. A path the user gave.
2. The sibling `../dotnet-backend-starter` (the normal layout: both repos under
   `D:\Work\Projects\starter`).
3. A second working directory of this session that contains `Core.Api/Controllers/`.

Confirm `Core.Api/Controllers/` exists under it. If it can't be found, ask for the path — never
audit against an imagined backend.

**Which backend revision?** State it in the report (`git -C <backend> rev-parse --abbrev-ref HEAD`
and short hash). Compare against what the user asked for: usually `stage`; when reviewing a
frontend branch built for an unmerged backend branch (e.g. `ws/stage-a-2`), check out or read that
branch instead (`git -C <backend> show <branch>:<path>` avoids switching the user's checkout).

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
| Verb + route | `[HttpGet]`/`[HttpPost]`/`[HttpPut]`/`[HttpDelete]` + template, e.g. `[HttpPut("{tenantId:guid}/members/{userId:guid}")]` |
| Permission | `[Authorize(Policy = PermissionCatalog.Policies.X)]`; some actions are handler-gated instead (platform-admin only) — read the handler when the attribute is just `[Authorize]` |
| Request shape | The command/query record bound from the body or route (`Core.Application/Features/<Domain>/...`) |
| Response shape | The `T` in `Result<T>`, usually a `*Response` record |

Read each record's file and list its public properties and C# types. Serialization rules in this
backend:

- **camelCase** property names (`IsPlatformAdmin` → `isPlatformAdmin`).
- **Enums are numbers** (no `JsonStringEnumConverter`): `TargetScope.ByTenant` arrives as `1`.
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

**Wire-to-app mappers.** During the workspace migration, the API layer may map backend wire names
to app names (e.g. a `toUser()` that turns wire `tenantId` into app `workspaceId`). Compare the
**wire-side** DTO (what the mapper reads/writes) against the backend, not the app-side interface.
A field that the app interface names differently but the mapper translates correctly is **not**
drift. A mapper that reads a wire field the backend doesn't send **is** drift.

Build the matching list.

---

## B4 — Diff and classify

Match backend endpoints to frontend functions by verb + route. Classify:

| Category | Condition |
|---|---|
| **Stale** | The frontend calls a route+verb no controller has any more (removed or renamed backend endpoint, e.g. `GET /roles/assignable` after Stage A3). Highest priority: it fails at runtime with 404/405. |
| **Shape drift — renamed/misspelled field** | A frontend field matches no backend field but a similar one exists (`tenantId` vs `workspaceId`, `isPlatformAdmin` vs `platformAdmin`). Highest priority: silently `undefined`. |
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
Backend: ../dotnet-backend-starter @ stage (a1b2c3d), 28 controllers scanned
Frontend: react-admin-starter @ ws/fe-rename (e4f5g6h)

## Summary
X stale, Y shape-drift, Z other finding(s) across N domain(s).

## Findings

### [Stale] Roles — GET /api/v1/roles/assignable
Backend: removed in A3 (no controller action)
Frontend: src/infrastructure/api/roleApi.ts apiGetAssignableRoles(), endpoint.config `assignableRoles`
Impact: 404 when the users create form loads roles
Fix: call apiGetWorkspaceAssignableRoles(workspaceId) (GET /tenants/{id}/assignable-roles)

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
- Afterwards run `npx tsc --noEmit -p tsconfig.json` and `npm run build`, and report the result.

---

## Hard constraints

- **Never** invent backend behaviour you haven't read in the backend source. If a file can't be
  found, say so.
- **Never** edit a frontend file before the user approves the specific fix in B6.
- **Never** edit the backend repo from this skill — backend-side problems go in the report as a
  request for the backend.
- **Never** switch the user's backend checkout to another branch; read other branches with
  `git -C <backend> show <branch>:<path>`.
- **Never** touch `src/domain/mock/*` — dead code, out of scope.
- If the backend can't be located, stop after B0. Auditing the frontend against itself is not a
  contract check.
