/**
 * Some list endpoints wrap their array payload in a paginated envelope
 * (e.g. `{ items: [...], pageNumber, pageSize, totalCount }`) instead of
 * returning a bare array — normalize either shape to a plain array so
 * callers never crash calling `.filter()`/`.map()` on an unexpected object.
 */
export function normalizeList<T>(
    payload: T[] | { items?: T[] } | null | undefined,
): T[] {
    if (Array.isArray(payload)) return payload
    if (payload && Array.isArray((payload as { items?: T[] }).items)) {
        return (payload as { items: T[] }).items
    }
    return []
}
