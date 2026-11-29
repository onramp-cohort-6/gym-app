# Changelog Feature — Design

## Context

The backend now has a fully implemented Changelog feature: `ChangelogReleases` / `ChangelogEntries` tables, seeded with the real release history, and a REST API under `/api/v1/changelog`. Two permissions gate it: `changelog.read` (granted to every role — SuperAdmin, Admin, User) and `changelog.write` (Admin + SuperAdmin only).

The frontend currently has a **static, hardcoded** Changelog page at `src/features/changelog/index.tsx` — a single file with no `hooks`/`interfaces`/`sections` split, a manually-maintained `logData` array, no API calls. It's already routed at `/changelog` (`authority: []`) and linked from the user profile dropdown, but has no sidebar nav entry.

This design replaces the static page with a real backend-driven feature, following the project's standard feature anatomy (`index.tsx` / `hooks/index.tsx` / `interfaces/index.ts` / `sections/*`), and adds full create/edit/delete management for users with `changelog.write`.

## Confirmed backend contract

Pulled directly from the live OpenAPI spec (`https://localhost:7025/openapi/v1.json`) and the Bruno collection already synced into `bruno/changelog/`:

| Method | Route | Permission | Request body | Notes |
|---|---|---|---|---|
| GET | `/changelog?page=&pageSize=` | `changelog.read` | — | Paginated envelope: `PaginatedApiResponse<IChangelogRelease[]>` (`payload`, `pageNumber`, `pageSize`, `totalCount`, `hasPreviousPage`, `hasNextPage`) |
| GET | `/changelog/{releaseId}` | `changelog.read` | — | `ApiResponse<IChangelogRelease>` |
| POST | `/changelog` | `changelog.write` | `{ version, releasedAt, entries: [{ type, description }] }` | `entries` has **no `sortOrder` field** — the backend assigns it from array position at insert time |
| PUT | `/changelog/{releaseId}` | `changelog.write` | `{ version?, releasedAt? }` | **Cannot touch entries at all** — no bulk-replace, no reorder |
| DELETE | `/changelog/{releaseId}` | `changelog.write` | — | Cascade-deletes entries |
| POST | `/changelog/{releaseId}/entries` | `changelog.write` | `{ type, description }` | Always appended at the end; no `sortOrder` in the request here either |
| DELETE | `/changelog/{releaseId}/entries/{entryId}` | `changelog.write` | — | — |

`type` is a **numeric enum** (`ChangelogEntryType: integer` in the OpenAPI schema). Confirmed values from the Bruno example bodies (`type: 0` on an "Added"-style description, `type: 4` on a "Fixed"-style description), matching the declared order "Added/Changed/Deprecated/Removed/Fixed/Security":

```
0 = Added, 1 = Changed, 2 = Deprecated, 3 = Removed, 4 = Fixed, 5 = Security
```

**Consequence for the UI:** since there's no reorder or bulk-entries-replace endpoint, drag-and-drop reordering only makes sense while composing a **new** release, before the first `POST /changelog` call. Once a release exists, its entries' order is permanent — you can only append a new entry (lands at the end) or delete an existing one.

## Data & types

`src/domain/interfaces/IChangelog.ts`:
```ts
export interface IChangelogEntry {
    id: string
    type: ChangelogEntryType
    description: string
    sortOrder: number
}

export interface IChangelogRelease {
    id: string
    version: string
    releasedAt: string // ISO 8601
    entries: IChangelogEntry[]
}
```

`src/domain/constants/changelogEntryType.constant.ts` (mirrors the existing `gender.constant.ts` numeric-enum-with-options-array idiom):
```ts
export const CHANGELOG_ENTRY_TYPE_OPTIONS = [
    { value: 0, label: 'Added' },
    { value: 1, label: 'Changed' },
    { value: 2, label: 'Deprecated' },
    { value: 3, label: 'Removed' },
    { value: 4, label: 'Fixed' },
    { value: 5, label: 'Security' },
] as const

export type ChangelogEntryType = (typeof CHANGELOG_ENTRY_TYPE_OPTIONS)[number]['value']

export function changelogEntryTypeLabel(type: ChangelogEntryType): string {
    return CHANGELOG_ENTRY_TYPE_OPTIONS.find((o) => o.value === type)?.label ?? 'Unknown'
}
```

## API layer

`src/configs/endpoint.config.ts` — add under a new `// Changelog` comment block:
```ts
changelog: '/changelog',
changelogById: (id: string) => `/changelog/${id}`,
changelogEntries: (releaseId: string) => `/changelog/${releaseId}/entries`,
changelogEntryById: (releaseId: string, entryId: string) => `/changelog/${releaseId}/entries/${entryId}`,
```

`src/infrastructure/api/changelogApi.ts` — new file, DTOs colocated per convention:
```ts
export interface ChangelogListParams { page?: number; pageSize?: number }
export interface CreateChangelogEntryDto { type: ChangelogEntryType; description: string }
export interface CreateChangelogReleaseDto { version: string; releasedAt: string; entries: CreateChangelogEntryDto[] }
export interface UpdateChangelogReleaseDto { version?: string; releasedAt?: string }

export async function apiGetChangelog(params: ChangelogListParams = {}) // -> PaginatedApiResponse<IChangelogRelease[]>
export async function apiGetChangelogById(releaseId: string) // -> ApiResponse<IChangelogRelease>
export async function apiCreateChangelogRelease(dto: CreateChangelogReleaseDto) // -> ApiResponse<IChangelogRelease>
export async function apiUpdateChangelogRelease(releaseId: string, dto: UpdateChangelogReleaseDto) // -> ApiResponse<IChangelogRelease>
export async function apiDeleteChangelogRelease(releaseId: string) // -> ApiResponse<null>
export async function apiAddChangelogEntry(releaseId: string, dto: CreateChangelogEntryDto) // -> ApiResponse<IChangelogEntry>
export async function apiDeleteChangelogEntry(releaseId: string, entryId: string) // -> ApiResponse<null>
```
Query params built via `URLSearchParams`, matching `notificationApi.ts`'s convention.

## Feature structure

```
src/features/changelog/
  index.tsx                        — page shell, no logic
  hooks/index.tsx                  — useChangelogState
  interfaces/index.ts              — State + section props
  sections/
    ChangelogTimeline/index.tsx    — the release/entry list + Load more
    ReleaseFormModal/index.tsx     — create AND edit (mode via `release` prop)
    DeleteReleaseModal/index.tsx   — confirm before deleting a whole release
    DeleteEntryModal/index.tsx     — confirm before deleting a single entry
```

`useChangelogState` owns:
- `releases: IChangelogRelease[]`, `page`, `hasNextPage`, `isLoading`, `isLoadingMore`
- `canWrite: boolean` — `user.authority?.includes('changelog.write') ?? false`
- Modal state: `formModalOpen` + `editingRelease` (null = create), `deleteReleaseTarget`, `deleteEntryTarget` (`{ releaseId, entry }`)
- Actions: `loadMore()`, `openCreate()`, `openEdit(release)`, `closeFormModal()`, `submitCreate(values)`, `submitUpdateRelease(releaseId, values)`, `addEntry(releaseId, entry)`, `confirmDeleteRelease()`, `confirmDeleteEntry()`

All write actions: call the API → toast success/error → refresh the affected release in local state (single-release refetch via `apiGetChangelogById` after an entry add/delete or a release update; full-list reload after create/delete-release) → close relevant modal/dialog.

## UI behavior

**List (`ChangelogTimeline`)** — same visual style as today's static page: `h4` "Changelog" heading, each release rendered as a bordered row with `v{version}` + formatted date, entries as a bulleted list rendered `- [{Label}] {description}` using `changelogEntryTypeLabel`. Additions:
- "New Release" button (top-right), visible only when `canWrite`
- Per-release edit (pencil) and delete (trash) icon buttons, visible only when `canWrite`
- "Load more" button at the bottom while `hasNextPage`, matching the account activity-log load-more pattern

**Create modal (`ReleaseFormModal`, `release: null`)** — react-hook-form + zod. Version text input, date picker (`releasedAt`). Entries managed via `useFieldArray`, each row a Type select (`CHANGELOG_ENTRY_TYPE_OPTIONS`) + description input + remove icon, wrapped in `DragDropContext` / `StrictModeDroppable` (`@hello-pangea/dnd`, already a dependency, currently unused) using `reoderArray` for the reorder-on-drop logic. Array order at submit time becomes each entry's position (hence `sortOrder`) in the single `POST /changelog` call.

**Edit modal (`ReleaseFormModal`, `release` populated)** — one modal, three independent zones, since the backend has no combined-save endpoint:
1. Version + Date fields with their own Save button → `PUT /changelog/{releaseId}`
2. Existing entries listed read-only, each with a delete icon → opens `DeleteEntryModal` → confirm → `DELETE .../entries/{entryId}` fires immediately
3. A small "Add entry" row (Type select + description input + Add button) → fires `POST .../entries` immediately on click, appending to the visible list

No drag-and-drop and no in-place text/type editing in this modal — not a UI restriction, a backend one (see Confirmed backend contract above).

**Delete confirmations** — both `DeleteReleaseModal` and `DeleteEntryModal` follow the existing app pattern (bespoke `Dialog`-based modal, red heading, confirm/cancel, `submitting` state), matching `DeleteUserModal`/`DeleteRoleModal`.

## Permissions & routing

- `canWrite = user.authority?.includes('changelog.write') ?? false`, computed once in `useChangelogState`, threaded as a prop into `ChangelogTimeline` — same pattern as `canManageUsers`/`canDeleteUsers` in the users feature.
- Route (`src/configs/routes.config/routes.config.ts`) already exists at `/changelog` with `authority: []` — left as-is, since `changelog.read` is granted to every role including plain `User`.
- Add a sidebar nav entry (currently missing) in `src/kit/configs/navigation.config/index.ts` as a top-level item, `authority: []`, icon key `changelog`. Register `changelog: <PiFileTextDuotone />` in `src/kit/configs/navigation-icon.config.tsx`, reusing the icon already used for the Changelog link in the profile dropdown.
- Existing profile-dropdown link (`src/kit/template/UserProfileDropdown.tsx`) is left as-is.

## Out of scope (backend limitation, not a choice)

- Editing an existing entry's `type`/`description` — no endpoint.
- Reordering entries once persisted — no endpoint, no `sortOrder` in any request body.
- Restoring a deleted release/entry — no endpoint.
