---
name: api-client-sync
description: Keeps the Flutter app's API layer in step with the backend contract. Compares the Dart client generated from /openapi/v1.json (S0.3) and the repositories in Core.Mobile/ with the backend's real controllers and DTOs, reports drift (missing, renamed or removed routes, changed fields, wrong verbs, date formats), and after approval regenerates the client and fixes the repositories. Use when the backend contract changed, after an OpenAPI export, when the S0.3 client is added or regenerated, when switching a repository from fake to stub or real data, or when asked to "sync the mobile client", "regenerate the Dart client" or "does the app match the API". Mirrors the Core.Client api-client-sync for Dart. Does NOT edit the backend. Reports first; edits only after approval.
---

# Core.Mobile api-client-sync

Run from `Core.Mobile/`. Only `fvm flutter` / `fvm dart`. The backend is the source of truth: this skill reads it, never edits it.

## Current state (verify, do not assume)

Until S0.3 lands (`#65`, generated Dart client and thin API files per domain) the app has **no generated client**: repositories are fakes shaped from the S0.1 stub DTOs and the ER diagram (`docs/gym/er-diagrams.md`). Step B0 decides which phase applies.

## Step B0: locate

1. Is there a generated client? `ls lib/data lib/api lib/infrastructure 2>/dev/null` and `grep -rn "openapi" pubspec.yaml README.md CLAUDE.md ../.github/workflows/mobile.yml`. Find the generator the team chose in S0.3 and the folder it writes to; read how that folder is meant to be regenerated before running anything.
2. Is the contract available? The backend serves `GET /openapi/v1.json` (Development and Staging; API https 7125, http 5121). The CI job `openapi` in `.github/workflows/mobile.yml` exports it on PRs into `stage` and on `workflow_dispatch`: prefer that artifact, or `curl` a locally running API. Never call a production backend.
3. Locate the backend source for the real contract: `Core.Api/Controllers/`, `Core.Application/Features/<Domain>/` (commands, queries, DTOs), `docs/backend/CLAUDE.md` (endpoint table and error codes).

State the phase: **Phase 0** (no client yet: check fakes against the stub DTOs), **Phase 1** (client exists: regenerate and diff), or **Phase 2** (repositories call the client).

## Step B1: scope

Targeted: only the domains the user names or the PR touches (`git diff --name-only origin/development...HEAD`). Full: every repository in `lib/features/*/*_repository.dart` and every generated model.

## Step B2: the backend's real contract

Build a table per endpoint the app uses: route, verb, auth, request body, response shape, error codes. Facts that always apply (`docs/backend/CLAUDE.md`):
- Base path `/api/v1`; every result is wrapped in `data`; errors are `Module.Reason` codes with a status (422 validation, 404, 409, 401, 403).
- Every `DateTimeOffset` is the string `ddMMyyyy HH:mm:ss`, always UTC; date-only values are `ddMMyyyy`. The Dart models must parse exactly that (not ISO 8601), keep UTC, and convert to the gym's time zone only for display.
- Paged lists answer `{ items, page, pageSize, totalCount, totalPages }`; the Home feed uses cursor paging.
- Access token short-lived (15 min) in the response body; refresh token is an HttpOnly cookie on the web but must be handled explicitly on mobile (agree the transport with the backend before wiring it; never log it).
- Media: presigned PUT then `POST /media/{id}/uploaded`; the app never sends bytes to the API.
- Gym scoping: the session workspace comes from the token; the app never sends a gym id the user could forge unless the route says so.

## Step B3: diff

Compare the contract with (a) the generated models and (b) the repositories and their fakes. Classify each difference:

| Kind | Example |
|---|---|
| Missing | route or field exists in the backend, not in the app |
| Removed | the app calls a route or reads a field the backend no longer has |
| Changed | type, nullability, enum values, verb, status code, date format |
| Invented | the app uses an endpoint or field no controller has: always a violation (CLAUDE.md: no invented endpoints) |
| Stub-only | field present only in the S0.1 stub, not in a real handler yet |

## Step B4: report (STOP here)

```
## api-client-sync: Core.Mobile (Phase N, targeted | full)
Contract source: <file or URL>, exported <date>
### Drift
| # | Domain | Endpoint | Kind | Backend says | App has | Fix |
### Repositories that can switch from fake to real/stub with no model change
### Needs a backend change (list for the backend owner, never edit it here)
### Verdict   IN SYNC | DRIFT
```

Ask which rows to fix. Do not edit anything before the answer.

## Step B5: approved fixes only

1. Regenerate with the project's generator exactly as S0.3 documents (no new generator, no new package without team agreement). Never hand-edit generated files: change the spec or the generator config instead.
2. Update thin API files and repositories per domain, one domain per commit-sized change. A repository maps generated models to the feature's own `_models.dart`; pages and providers never see generated types.
3. Keep fakes in step with the real shape so tests keep running offline.
4. Run `fvm dart format .`, `fvm flutter analyze`, then the tests of the touched features, then the suite once.
5. Report what changed, what still needs the backend, and any field that stays a guess.

## Hard constraints

- Never edit the backend or its OpenAPI output; never invent an endpoint, field or error code.
- Never put a token, key or real response containing personal data in a file or the report.
- Never commit or push from here. Generated output goes to the folder S0.3 defines and nowhere else.
- Only `fvm flutter` / `fvm dart`.
