/**
 * Shared shape of the paged admin lists (workspaces, workspace members, roles, open invites, API keys,
 * assignable roles). Matches the backend `PagedResponse<T>` envelope.
 */
export interface PagedResult<T> {
    items: T[]
    page: number
    pageSize: number
    totalCount: number
    totalPages: number
}

/**
 * Cursor page of the gym streams (feed, comments, standings, story viewers; the backend `CursorPage<T>`).
 * `nextCursor` is opaque and null on the last page. The offset page of the gym staff tables is `PagedResult<T>`.
 */
export interface CursorPage<T> {
    items: T[]
    nextCursor: string | null
}

/** Query parameters of a cursor page: `take` defaults to 20 on the server, at most 50. */
export interface CursorParams {
    cursor?: string
    take?: number
}

/** Query parameters every paged list accepts; `search` only where the endpoint supports it. */
export interface PageParams {
    page?: number
    pageSize?: number
    search?: string
}

/** Largest page the server serves; a bigger `pageSize` is clamped to it. */
export const MAX_PAGE_SIZE = 100

/** Builds `?page=..&pageSize=..&search=..`, leaving out unset values. */
export function pageQuery(params: PageParams = {}): string {
    const entries: [string, string][] = []
    if (params.page !== undefined) entries.push(['page', String(params.page)])
    if (params.pageSize !== undefined)
        entries.push(['pageSize', String(params.pageSize)])
    if (params.search) entries.push(['search', params.search])
    return entries.length ? `?${new URLSearchParams(entries).toString()}` : ''
}

/** Reads a paged payload (or, defensively, a bare array) into a `PagedResult`, mapping each row. */
export function toPagedResult<TWire, T>(
    payload: PagedResult<TWire> | TWire[] | null | undefined,
    map: (wire: TWire) => T,
): PagedResult<T> {
    if (Array.isArray(payload)) {
        return {
            items: payload.map(map),
            page: 1,
            pageSize: payload.length,
            totalCount: payload.length,
            totalPages: 1,
        }
    }
    if (!payload) {
        return { items: [], page: 1, pageSize: 0, totalCount: 0, totalPages: 0 }
    }
    return { ...payload, items: (payload.items ?? []).map(map) }
}

/** Safety stop so a misbehaving server can never keep a picker loading forever. */
const MAX_PAGES = 50

/**
 * Reads every page of a list, for pickers and lookups that need the whole (small) set. Uses the largest page
 * size, so a typical deployment costs one request.
 */
export async function fetchAllPages<T>(
    fetchPage: (page: number) => Promise<PagedResult<T>>,
): Promise<T[]> {
    const all: T[] = []
    for (let page = 1; page <= MAX_PAGES; page++) {
        const result = await fetchPage(page)
        all.push(...result.items)
        if (page >= result.totalPages) break
    }
    return all
}
