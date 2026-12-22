import { ParseError } from '@/core'

/**
 * The three wire formats of the gym API (docs/gym/api-contract.md, "Conventions"). The generated types keep them
 * as strings; convert at the edge with these helpers.
 *
 * - Timestamp `ddMMyyyy HH:mm:ss`, always UTC: a real instant, so it becomes a `Date`.
 * - Gym date `ddMMyyyy` (`startsOn`, `dueOn`, query dates): a gym-local calendar day.
 * - Gym time `HH:mm` (opening hours, session start): a gym-local wall-clock time.
 *
 * Gym dates and times are NOT instants: they never become a `Date`, because a `Date` would shift them into the
 * viewer's time zone. They are plain `{ year, month, day }` and `{ hour, minute }` values.
 */

/** A gym-local calendar day. `month` is 1-12. */
export interface GymDate {
    year: number
    month: number
    day: number
}

/** A gym-local wall-clock time, 00:00 to 23:59. */
export interface GymTime {
    hour: number
    minute: number
}

const TIMESTAMP = /^(\d{2})(\d{2})(\d{4}) (\d{2}):(\d{2}):(\d{2})$/
const DATE = /^(\d{2})(\d{2})(\d{4})$/
const TIME = /^([01]\d|2[0-3]):([0-5]\d)$/

const pad = (value: number, length = 2): string =>
    String(value).padStart(length, '0')

function isRealDay(year: number, month: number, day: number): boolean {
    if (month < 1 || month > 12 || day < 1) return false
    // Day 0 of the next month is the last day of this one (UTC, so no zone or DST effect).
    return day <= new Date(Date.UTC(year, month, 0)).getUTCDate()
}

/** `ddMMyyyy HH:mm:ss` (UTC) to a `Date`. Throws `ParseError` on anything else. */
export function parseTimestamp(value: string): Date {
    const match = TIMESTAMP.exec(value)
    if (match) {
        const [day, month, year, hour, minute, second] = match
            .slice(1)
            .map(Number)
        if (
            isRealDay(year, month, day) &&
            hour < 24 &&
            minute < 60 &&
            second < 60
        ) {
            return new Date(
                Date.UTC(year, month - 1, day, hour, minute, second),
            )
        }
    }
    throw new ParseError(`Not a ddMMyyyy HH:mm:ss timestamp: "${value}"`)
}

/** A `Date` to `ddMMyyyy HH:mm:ss` in UTC; milliseconds are dropped. */
export function formatTimestamp(value: Date): string {
    if (Number.isNaN(value.getTime())) {
        throw new ParseError('Cannot format an invalid Date.')
    }
    return (
        `${pad(value.getUTCDate())}${pad(value.getUTCMonth() + 1)}${pad(value.getUTCFullYear(), 4)} ` +
        `${pad(value.getUTCHours())}:${pad(value.getUTCMinutes())}:${pad(value.getUTCSeconds())}`
    )
}

/** `ddMMyyyy` to a `GymDate`. Throws `ParseError` on a malformed value or a day that does not exist. */
export function parseGymDate(value: string): GymDate {
    const match = DATE.exec(value)
    if (match) {
        const [day, month, year] = match.slice(1).map(Number)
        if (isRealDay(year, month, day)) return { year, month, day }
    }
    throw new ParseError(`Not a ddMMyyyy date: "${value}"`)
}

/** A `GymDate` to `ddMMyyyy`. */
export function formatGymDate(value: GymDate): string {
    if (!isRealDay(value.year, value.month, value.day)) {
        throw new ParseError(
            `Not a real day: ${value.year}-${value.month}-${value.day}`,
        )
    }
    return `${pad(value.day)}${pad(value.month)}${pad(value.year, 4)}`
}

/** `HH:mm` to a `GymTime`. Throws `ParseError` on anything else. */
export function parseGymTime(value: string): GymTime {
    const match = TIME.exec(value)
    if (!match) throw new ParseError(`Not an HH:mm time: "${value}"`)
    return { hour: Number(match[1]), minute: Number(match[2]) }
}

/** A `GymTime` to `HH:mm`. */
export function formatGymTime(value: GymTime): string {
    const { hour, minute } = value
    if (
        !Number.isInteger(hour) ||
        !Number.isInteger(minute) ||
        hour < 0 ||
        hour > 23 ||
        minute < 0 ||
        minute > 59
    ) {
        throw new ParseError(`Not a time of day: ${hour}:${minute}`)
    }
    return `${pad(hour)}:${pad(minute)}`
}
