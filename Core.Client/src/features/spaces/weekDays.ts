import type { DayOfWeek } from '@/infrastructure/api/gym/sessionsApi'
import type { WeekDay } from './interfaces'

/** The gym week starts on Monday. */
const DAYS: DayOfWeek[] = [
    'Monday',
    'Tuesday',
    'Wednesday',
    'Thursday',
    'Friday',
    'Saturday',
    'Sunday',
]

/** Day names in the display language. 1 January 2024 was a Monday; UTC on both sides, so no zone shifts it. */
export function weekDays(language: string): WeekDay[] {
    const name = new Intl.DateTimeFormat(language, {
        weekday: 'short',
        timeZone: 'UTC',
    })
    return DAYS.map((value, index) => ({
        value,
        label: name.format(new Date(Date.UTC(2024, 0, 1 + index))),
    }))
}
