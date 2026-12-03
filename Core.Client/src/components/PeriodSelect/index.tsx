import { Select, Input } from '@/kit/ui'
import {
    PERIOD_OPTIONS,
    computeDateRange,
    type PeriodPreset,
    type DateRange,
} from '@/utils/periodRange'

type PeriodOption = { value: PeriodPreset; label: string }

export interface PeriodSelectProps {
    value: PeriodPreset
    lastNMonths?: number
    onChange: (
        period: PeriodPreset,
        lastNMonths: number | undefined,
        range: DateRange | null,
    ) => void
    size?: 'sm' | 'md' | 'lg'
}

// Daily/Weekly/Monthly/Quarterly/Yearly/Last-N-Months compute a concrete dateFrom/dateTo pair
// (via computeDateRange) and hand it to onChange immediately — the backend only ever sees
// those two dates, exactly like the existing manual from/to pickers it already accepts.
// "Custom range" computes nothing (range: null) — the caller falls through to its own raw
// DatePicker pair, unchanged from before this component existed.
const PeriodSelect = ({
    value,
    lastNMonths = 2,
    onChange,
    size = 'md',
}: PeriodSelectProps) => {
    const handlePeriodChange = (option: PeriodOption | null) => {
        const period = option?.value ?? 'monthly'
        if (period === 'custom') {
            onChange(period, undefined, null)
        } else {
            onChange(
                period,
                period === 'lastNMonths' ? lastNMonths : undefined,
                computeDateRange(period, lastNMonths),
            )
        }
    }

    const handleLastNMonthsChange = (raw: string) => {
        const n = parseInt(raw, 10) || 1
        onChange('lastNMonths', n, computeDateRange('lastNMonths', n))
    }

    return (
        <div className="flex items-center gap-2">
            <Select<PeriodOption>
                size={size}
                options={PERIOD_OPTIONS}
                value={PERIOD_OPTIONS.find((o) => o.value === value) ?? null}
                className="select-bordered min-w-[160px]"
                onChange={handlePeriodChange}
            />
            {value === 'lastNMonths' && (
                <Input
                    size={size}
                    type="number"
                    min={1}
                    step="1"
                    value={lastNMonths}
                    className="w-20"
                    onChange={(e) => handleLastNMonthsChange(e.target.value)}
                />
            )}
        </div>
    )
}

export default PeriodSelect
