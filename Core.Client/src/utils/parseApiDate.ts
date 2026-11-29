/**
 * The backend serializes every `DateTimeOffset` as `ddMMyyyy HH:mm:ss` in UTC
 * (see `DateTimeOffsetFormatConverter` in Core.Api) instead of ISO 8601 — so
 * `new Date(apiValue)` reliably produces `Invalid Date`. Always go through this
 * parser (or `formatApiDate`/`formatApiDateTime` below) for any date/time string
 * that came from the API.
 */
export function parseApiDate(value: string | null | undefined): Date | null {
    if (!value) return null

    const match = /^(\d{2})(\d{2})(\d{4}) (\d{2}):(\d{2}):(\d{2})$/.exec(value)
    if (match) {
        const [, dd, mm, yyyy, hh, min, ss] = match
        const utcMs = Date.UTC(+yyyy, +mm - 1, +dd, +hh, +min, +ss)
        return new Date(utcMs)
    }

    // Fall back to native parsing (ISO 8601, etc.) for any value that isn't
    // in the custom format.
    const fallback = new Date(value)
    return isNaN(fallback.getTime()) ? null : fallback
}

export function formatApiDate(
    value: string | null | undefined,
    options: Intl.DateTimeFormatOptions = {
        month: 'short',
        day: 'numeric',
        year: 'numeric',
    },
): string {
    const date = parseApiDate(value)
    return date ? date.toLocaleDateString('en-US', options) : '—'
}

export function formatApiDateTime(value: string | null | undefined): string {
    const date = parseApiDate(value)
    return date ? date.toLocaleString() : '—'
}
