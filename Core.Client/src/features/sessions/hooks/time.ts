import {
    formatGymDate,
    parseGymDate,
    parseTimestamp,
} from '@/infrastructure/api/gym/dates'
import type { StaffSessionDto } from '@/infrastructure/api/gym/sessionsApi'

/*
 * The calendar runs with `timeZone="UTC"`, so a "UTC" Date here only carries gym wall-clock numbers and is never
 * shifted into the viewer's zone.
 */

/** `ddMMyyyy` to the `yyyy-mm-dd` of a native date input. */
export function toInputDate(value: string): string {
    const { year, month, day } = parseGymDate(value)
    return new Date(Date.UTC(year, month - 1, day)).toISOString().slice(0, 10)
}

/** `yyyy-mm-dd` to `ddMMyyyy`. */
export function fromInputDate(value: string): string {
    const [year, month, day] = value.split('-').map(Number)
    return formatGymDate({ year, month, day })
}

export function calendarDay(value: Date): string {
    return formatGymDate({
        year: value.getUTCFullYear(),
        month: value.getUTCMonth() + 1,
        day: value.getUTCDate(),
    })
}

export function sessionTimes(session: StaffSessionDto) {
    const start = `${toInputDate(session.localDate)}T${session.localStartTime}:00`
    const length =
        parseTimestamp(session.endsAt).getTime() -
        parseTimestamp(session.startsAt).getTime()
    const end = new Date(Date.parse(`${start}Z`) + length)
        .toISOString()
        .slice(0, 19)
    return { start, end }
}
