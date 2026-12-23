import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import useListPage from '@/components/ListPage/hooks/useListPage'
import useUnavailable from '@/features/gym/shared/useUnavailable'
import { parseTimestamp } from '@/infrastructure/api/gym/dates'
import {
    apiCreateDoublePointsWindow,
    apiDeleteDoublePointsWindow,
    apiGetDoublePointsWindows,
    apiUpdateDoublePointsWindow,
} from '@/infrastructure/api/gym/pointsApi'
import useRules from './useRules'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    DoublePointsWindowDto,
    SaveDoublePointsWindowRequest,
} from '@/infrastructure/api/gym/pointsApi'
import type { PointRulesState } from '../interfaces'

const formatWhen = (value: string) => parseTimestamp(value).toLocaleString()

export default function usePointRules(): PointRulesState {
    const { t } = useTranslation()
    const { unavailable, track } = useUnavailable()
    const rules = useRules(track)

    const labels = useMemo(
        () => ({
            add: t('gym.points.addWindow'),
            edit: t('gym.points.edit'),
            remove: t('gym.points.delete'),
            cancel: t('gym.points.cancel'),
            createTitle: t('gym.points.addWindow'),
            editTitle: t('gym.points.editWindow'),
            removeTitle: t('gym.points.deleteWindowTitle'),
            removeMessage: (name: string) =>
                t('gym.points.deleteWindowMessage', { name }),
            created: t('gym.points.windowCreated'),
            updated: t('gym.points.windowUpdated'),
            removed: t('gym.points.windowDeleted'),
            saveFailed: t('gym.points.saveFailed'),
            loadFailed: t('gym.points.loadFailed'),
            retry: t('gym.points.retry'),
            removeFailed: t('gym.points.deleteFailed'),
        }),
        [t],
    )

    const windows = useListPage<
        DoublePointsWindowDto,
        SaveDoublePointsWindowRequest
    >({
        getId: (window) => window.id,
        getName: (window) => window.name,
        labels,
        // The endpoint returns every window at once.
        fetchPage: async ({ page = 1, pageSize = 20 }) => {
            const all = await track(apiGetDoublePointsWindows())
            const start = (page - 1) * pageSize
            return {
                items: all.slice(start, start + pageSize),
                page,
                pageSize,
                totalCount: all.length,
                totalPages: Math.ceil(all.length / pageSize),
            }
        },
        create: (values) => apiCreateDoublePointsWindow(values),
        update: (window, values) =>
            apiUpdateDoublePointsWindow(window.id, values),
        remove: (window) => apiDeleteDoublePointsWindow(window.id),
    })

    const columns: ColumnDef<DoublePointsWindowDto>[] = useMemo(
        () => [
            {
                id: 'name',
                header: t('gym.points.name'),
                cell: ({ row }) => row.original.name,
            },
            {
                id: 'startsAt',
                header: t('gym.points.starts'),
                cell: ({ row }) => formatWhen(row.original.startsAt),
            },
            {
                id: 'endsAt',
                header: t('gym.points.ends'),
                cell: ({ row }) => formatWhen(row.original.endsAt),
            },
            {
                id: 'multiplier',
                header: t('gym.points.multiplier'),
                cell: ({ row }) => (
                    <span dir="ltr">×{row.original.multiplier}</span>
                ),
            },
        ],
        [t],
    )

    return { rules, windows, columns, unavailable }
}
