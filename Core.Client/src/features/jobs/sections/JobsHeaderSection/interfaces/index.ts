import type { DateRange, PeriodPreset } from '@/utils/periodRange'

export interface JobsHeaderSectionProps {
    period: PeriodPreset
    lastNMonths?: number
    range: DateRange
    error: string
    loading: boolean
    onPeriodChange: (
        period: PeriodPreset,
        months: number | undefined,
        range: DateRange | null,
    ) => void
    onRangeChange: (range: DateRange) => void
    onRefresh: () => void
}
