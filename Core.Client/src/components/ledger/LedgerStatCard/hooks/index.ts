import { formatCurrency } from '@/utils/format'
import type {
    LedgerStatDelta,
    LedgerStatFormat,
    LedgerStatTone,
} from '../interfaces'

// Full literal class strings so Tailwind picks them up — never concatenated.
export const toneChipClass: Record<LedgerStatTone, string> = {
    blue: 'bg-blue-100 text-blue-600 dark:bg-blue-500/15 dark:text-blue-300',
    emerald:
        'bg-emerald-100 text-emerald-600 dark:bg-emerald-500/15 dark:text-emerald-300',
    rose: 'bg-rose-100 text-rose-600 dark:bg-rose-500/15 dark:text-rose-300',
    amber: 'bg-amber-100 text-amber-600 dark:bg-amber-500/15 dark:text-amber-300',
    violet: 'bg-violet-100 text-violet-600 dark:bg-violet-500/15 dark:text-violet-300',
    cyan: 'bg-cyan-100 text-cyan-600 dark:bg-cyan-500/15 dark:text-cyan-300',
    slate: 'bg-slate-100 text-slate-600 dark:bg-slate-500/15 dark:text-slate-300',
}

export function formatStatValue(
    value: number,
    format: LedgerStatFormat,
    currencyCode: string,
): string {
    switch (format) {
        case 'count':
            return Math.round(value).toLocaleString()
        case 'percent':
            return `${value.toFixed(1)}%`
        default:
            return formatCurrency(value, currencyCode)
    }
}

/** Once the formatted value passes this many characters the phone card swaps
 *  to compact ("$5.6K") so it never wraps or clips at big text sizes (§2.2b);
 *  the full string goes into the (i) / long-press title instead. */
export const COMPACT_VALUE_LENGTH = 10

export function formatStatValueCompact(
    value: number,
    format: LedgerStatFormat,
    currencyCode: string,
): string {
    if (format === 'percent')
        return formatStatValue(value, format, currencyCode)
    try {
        return new Intl.NumberFormat(undefined, {
            notation: 'compact',
            maximumFractionDigits: 1,
            ...(format === 'currency'
                ? {
                      style: 'currency',
                      currency: currencyCode,
                      currencyDisplay: 'narrowSymbol',
                  }
                : {}),
        }).format(value)
    } catch {
        return formatStatValue(value, format, currencyCode)
    }
}

export function deltaPresentation(delta: LedgerStatDelta): {
    arrow: string
    text: string
    className: string
} {
    const { value, goodWhen } = delta
    if (!Number.isFinite(value) || value === 0) {
        return {
            arrow: '',
            text: '0.0%',
            className: 'text-slate-500 dark:text-slate-400',
        }
    }
    const up = value > 0
    const good = up === (goodWhen === 'up')
    return {
        arrow: up ? '▲' : '▼',
        text: `${up ? '+' : '-'}${Math.abs(value).toFixed(1)}%`,
        className: good
            ? 'text-emerald-600 dark:text-emerald-400'
            : 'text-rose-600 dark:text-rose-400',
    }
}
