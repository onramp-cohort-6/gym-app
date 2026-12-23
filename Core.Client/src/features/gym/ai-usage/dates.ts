/** `yyyy-mm-dd` (a date input) to the gym API's `ddMMyyyy`. Plain strings: a gym day never becomes a `Date`. */
export function toGymDate(inputDate: string): string {
    const [year, month, day] = inputDate.split('-')
    return `${day}${month}${year}`
}

/** A day as `yyyy-mm-dd`, counted from the browser's calendar. */
export function inputDate(daysAgo = 0): string {
    const date = new Date()
    date.setDate(date.getDate() - daysAgo)
    const pad = (value: number) => String(value).padStart(2, '0')
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
}

/** `ddMMyyyy` to `dd/MM/yyyy` for display. */
export function showGymDate(value: string): string {
    return `${value.slice(0, 2)}/${value.slice(2, 4)}/${value.slice(4)}`
}

/** Every day from `from` to `to` (both `yyyy-mm-dd`), as `ddMMyyyy`, newest first. */
export function daysBetween(from: string, to: string): string[] {
    const days: string[] = []
    const cursor = new Date(`${to}T00:00:00Z`)
    const end = new Date(`${from}T00:00:00Z`)
    while (cursor >= end && days.length < 366) {
        days.push(toGymDate(cursor.toISOString().slice(0, 10)))
        cursor.setUTCDate(cursor.getUTCDate() - 1)
    }
    return days
}
