/**
 * Date inputs hold `yyyy-mm-dd`; the gym API wants a gym-local `ddMMyyyy`. Both are plain strings here: a gym
 * day never becomes a `Date`, so the viewer's time zone cannot shift it.
 */

const INPUT_DATE = /^(\d{4})-(\d{2})-(\d{2})$/

/** `yyyy-mm-dd` to `ddMMyyyy`. */
export function toGymDate(inputDate: string): string {
    const match = INPUT_DATE.exec(inputDate)
    if (!match) throw new Error(`Not a yyyy-mm-dd date: "${inputDate}"`)
    return `${match[3]}${match[2]}${match[1]}`
}

/** A day as `yyyy-mm-dd`, counted from the browser's own calendar (the viewer's day, not the gym's). */
export function inputDate(daysAgo = 0): string {
    const date = new Date()
    date.setDate(date.getDate() - daysAgo)
    const pad = (value: number) => String(value).padStart(2, '0')
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
}
