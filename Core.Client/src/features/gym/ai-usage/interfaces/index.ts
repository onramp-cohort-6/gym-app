import type { ColumnDef } from '@tanstack/react-table'
import type { AiUsageItemDto } from '@/infrastructure/api/gym/aiUsageApi'

export interface AiUsageTotals {
    requests: number
    tokens: number
    costUsd: number
}

export interface AiUsageState {
    /** `yyyy-mm-dd`, what the date inputs hold. */
    from: string
    to: string
    setRange: (patch: { from?: string; to?: string }) => void
    rows: AiUsageItemDto[]
    totals: AiUsageTotals
    columns: ColumnDef<AiUsageItemDto>[]
    isLoading: boolean
    /** True while the page shows sample rows because the route is flagged coming soon. */
    isDemo: boolean
    errorMessage: string | null
    retry: () => void
}

export interface UsageRangeProps {
    from: string
    to: string
    onChange: (patch: { from?: string; to?: string }) => void
}

export interface UsageTotalsProps {
    totals: AiUsageTotals
}
