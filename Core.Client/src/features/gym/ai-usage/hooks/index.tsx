import { useCallback, useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { isFeatureAvailable } from '@/configs/features.config'
import { apiGetAiUsage } from '@/infrastructure/api/gym/aiUsageApi'
import { ApiError } from '@/core'
import { money } from '../format'
import { inputDate, showGymDate, toGymDate } from '../dates'
import { sampleAiUsage } from '../sampleData'
import type { ColumnDef } from '@tanstack/react-table'
import type { AiUsageItemDto } from '@/infrastructure/api/gym/aiUsageApi'
import type { AiUsageState } from '../interfaces'

export default function useAiUsage(): AiUsageState {
    const { t } = useTranslation()
    const [from, setFrom] = useState(() => inputDate(6))
    const [to, setTo] = useState(() => inputDate())
    const [rows, setRows] = useState<AiUsageItemDto[]>([])
    const [isLoading, setIsLoading] = useState(false)
    const [errorMessage, setErrorMessage] = useState<string | null>(null)
    const [reloadToken, setReloadToken] = useState(0)

    const isDemo = !isFeatureAvailable('aiUsage')
    const rangeIsValid = Boolean(from) && Boolean(to) && from <= to

    useEffect(() => {
        setErrorMessage(null)
        if (!rangeIsValid) {
            setRows([])
            return
        }
        // While flagged, no request is made: the page shows sample rows.
        if (isDemo) {
            setRows(sampleAiUsage(from, to))
            return
        }
        let cancelled = false
        setIsLoading(true)
        apiGetAiUsage({ from: toGymDate(from), to: toGymDate(to) })
            .then((items) => !cancelled && setRows(items))
            .catch((error: unknown) => {
                if (cancelled) return
                setRows([])
                setErrorMessage(
                    error instanceof ApiError && error.message
                        ? error.message
                        : t('gym.aiUsage.loadFailed'),
                )
            })
            .finally(() => !cancelled && setIsLoading(false))
        return () => {
            cancelled = true
        }
    }, [from, to, rangeIsValid, isDemo, reloadToken, t])

    const setRange = useCallback((patch: { from?: string; to?: string }) => {
        if (patch.from !== undefined) setFrom(patch.from)
        if (patch.to !== undefined) setTo(patch.to)
    }, [])
    const retry = useCallback(() => setReloadToken((token) => token + 1), [])

    // Newest day first; within a day, the costliest feature first.
    const sorted = useMemo(
        () =>
            [...rows].sort((a, b) => {
                const day = (v: string) =>
                    `${v.slice(4)}${v.slice(2, 4)}${v.slice(0, 2)}`
                return (
                    day(b.date).localeCompare(day(a.date)) ||
                    b.costUsd - a.costUsd
                )
            }),
        [rows],
    )

    const totals = useMemo(
        () => ({
            requests: rows.reduce((sum, row) => sum + row.requests, 0),
            tokens: rows.reduce(
                (sum, row) => sum + row.promptTokens + row.completionTokens,
                0,
            ),
            costUsd: rows.reduce((sum, row) => sum + row.costUsd, 0),
        }),
        [rows],
    )

    const columns: ColumnDef<AiUsageItemDto>[] = useMemo(
        () => [
            {
                id: 'date',
                header: t('gym.aiUsage.day'),
                cell: ({ row }) => showGymDate(row.original.date),
            },
            {
                id: 'feature',
                header: t('gym.aiUsage.feature'),
                cell: ({ row }) => (
                    <span className="font-medium">
                        {t(`gym.aiUsage.features.${row.original.feature}`, {
                            defaultValue: row.original.feature,
                        })}
                    </span>
                ),
            },
            {
                id: 'requests',
                header: t('gym.aiUsage.requests'),
                cell: ({ row }) => row.original.requests.toLocaleString(),
            },
            {
                id: 'promptTokens',
                header: t('gym.aiUsage.promptTokens'),
                cell: ({ row }) => row.original.promptTokens.toLocaleString(),
            },
            {
                id: 'completionTokens',
                header: t('gym.aiUsage.completionTokens'),
                cell: ({ row }) =>
                    row.original.completionTokens.toLocaleString(),
            },
            {
                id: 'cost',
                header: t('gym.aiUsage.cost'),
                cell: ({ row }) => money(row.original.costUsd),
            },
        ],
        [t],
    )

    return {
        from,
        to,
        setRange,
        rows: sorted,
        totals,
        columns,
        isLoading,
        isDemo,
        errorMessage,
        retry,
    }
}
