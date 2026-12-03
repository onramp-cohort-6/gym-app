import dayjs from 'dayjs'

// Daily/Weekly/Monthly/Quarterly/Yearly mean the CURRENT calendar period (this week/month/
// quarter/year) — matches the backend Dashboard's own `currentMonthStart` convention.
// lastNMonths is a trailing window ending today (covers "last two months"/"half year").
// custom leaves dateFrom/dateTo exactly as the user typed them into the raw DatePicker pair —
// this utility is never called for that case.
export type PeriodPreset =
    | 'daily'
    | 'weekly'
    | 'monthly'
    | 'quarterly'
    | 'yearly'
    | 'lastNMonths'
    | 'custom'

export interface DateRange {
    dateFrom: string
    dateTo: string
}

const ISO = (d: dayjs.Dayjs) => d.toISOString()

/**
 * Computes a concrete [dateFrom, dateTo] ISO pair for the given period preset — the ONLY place
 * "what does Monthly/Quarterly/etc. mean" is decided. The backend never sees the preset itself,
 * only these two dates, exactly like the existing manual from/to pickers it already accepts.
 */
export function computeDateRange(
    period: Exclude<PeriodPreset, 'custom'>,
    lastNMonths = 2,
    reference: dayjs.Dayjs = dayjs(),
): DateRange {
    switch (period) {
        case 'daily':
            return {
                dateFrom: ISO(reference.startOf('day')),
                dateTo: ISO(reference.endOf('day')),
            }
        case 'weekly':
            return {
                dateFrom: ISO(reference.startOf('week')),
                dateTo: ISO(reference.endOf('week')),
            }
        case 'monthly':
            return {
                dateFrom: ISO(reference.startOf('month')),
                dateTo: ISO(reference.endOf('month')),
            }
        case 'quarterly': {
            // No dayjs quarter plugin dependency — the quarter's first month is simply the
            // month index rounded down to the nearest multiple of 3.
            const quarterStartMonth = Math.floor(reference.month() / 3) * 3
            const start = reference.month(quarterStartMonth).startOf('month')
            return {
                dateFrom: ISO(start),
                dateTo: ISO(start.add(2, 'month').endOf('month')),
            }
        }
        case 'yearly':
            return {
                dateFrom: ISO(reference.startOf('year')),
                dateTo: ISO(reference.endOf('year')),
            }
        case 'lastNMonths':
            return {
                dateFrom: ISO(
                    reference.subtract(lastNMonths, 'month').startOf('day'),
                ),
                dateTo: ISO(reference.endOf('day')),
            }
    }
}

export const PERIOD_OPTIONS: { value: PeriodPreset; label: string }[] = [
    { value: 'daily', label: 'Daily' },
    { value: 'weekly', label: 'Weekly' },
    { value: 'monthly', label: 'Monthly' },
    { value: 'quarterly', label: 'Quarterly' },
    { value: 'yearly', label: 'Yearly' },
    { value: 'lastNMonths', label: 'Last N months' },
    { value: 'custom', label: 'Custom range' },
]
